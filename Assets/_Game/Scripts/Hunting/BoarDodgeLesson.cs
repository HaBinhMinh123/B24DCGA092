using System.Linq;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.World;
using UnityEngine;

namespace MineDemo.Hunting
{
    public static class BoarDodgeLesson
    {
        public enum Phase { None, Waiting, Dashed }
        public static Phase Now { get; private set; }
        public static HuntableAnimal Boar { get; private set; }
        public static bool Holding => Now == Phase.Waiting;
        public static bool Active => Now != Phase.None;
        public static string LastResult { get; private set; } = "";
        public static int Attempts { get; private set; }
        public const float LeadSeconds = .3f;
        public const string Title = "LỢN ĐANG LAO TỚI!";

        static Vector2 line, origin, side;
        static bool dashWasOn;
        static PlayerMovement movement;
        static Transform player;

        static bool IsBoar(HuntableAnimal a) => a != null && a.Aggressive && a.Meat != null && a.Meat.Id == "boar_meat";

        public static bool Hold(HuntableAnimal boar, Transform target, Vector2 direction, float speed, float reach)
        {
            if (Now == Phase.None)
            {
                var game = GameSession.Instance;
                if (game == null || game.BoarDodgeDone || !IsBoar(boar) || target == null) return false;
                if (!Imminent(boar.transform.position, target.position, direction, speed, reach)) return false;
                if (!DashPossible(target, direction) || OtherDanger(boar, target)) return false;
                var coach = Object.FindAnyObjectByType<IslandTutorial>();
                if (coach == null) return false;
                Begin(boar, target, direction, coach);
                return true;
            }
            if (boar != Boar) return false;
            if (Now == Phase.Waiting) Wait();
            return Now == Phase.Waiting;
        }

        public static bool Freezes(HuntableAnimal animal) => Now == Phase.Waiting && animal != Boar;

        public static bool Shielded(HuntableAnimal boar)
        {
            if (boar != Boar || Now != Phase.Dashed) return false;
            Fail();
            return true;
        }

        public static void ChargeOver(HuntableAnimal boar)
        {
            if (boar != Boar || Now != Phase.Dashed) return;
            Vector2 p = player != null ? (Vector2)player.position : origin;
            float lateral = Mathf.Abs(line.x * (p.y - origin.y) - line.y * (p.x - origin.x));
            if (lateral >= .9f) Succeed(); else Fail();
        }

        public static void Gone(HuntableAnimal boar) { if (boar == Boar && Active) Cancel(""); }

        static bool Imminent(Vector2 boar, Vector2 target, Vector2 direction, float speed, float reach)
        {
            Vector2 to = target - boar;
            float along = Vector2.Dot(to, direction);
            float lateral = Mathf.Abs(direction.x * to.y - direction.y * to.x);
            return along > 0 && lateral < reach + .2f && to.magnitude - reach <= speed * LeadSeconds;
        }

        static bool DashPossible(Transform target, Vector2 direction)
        {
            var mv = target.GetComponent<PlayerMovement>();
            var input = target.GetComponent<PlayerInputController>();
            if (mv == null || !mv.CanDash || input != null && input.GameplayBlocked || !PlayerStamina.CanAfford(PlayerStamina.Action.Dash)) return false;
            Vector2 perp = new Vector2(-direction.y, direction.x);
            return Room(target.position, perp) || Room(target.position, -perp);
        }

        static readonly Collider2D[] hits = new Collider2D[6];
        static bool Room(Vector2 from, Vector2 dir)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            foreach (float d in new[] { .8f, 1.6f })
            {
                Vector2 p = from + dir * d;
                if (WalkableSurface2D.FindAt(p) == null) return false;
                int n = Physics2D.OverlapCircle(p, .2f, filter, hits);
                for (int i = 0; i < n; i++)
                    if (hits[i].attachedRigidbody == null || hits[i].attachedRigidbody.bodyType != RigidbodyType2D.Dynamic) return false;
            }
            return true;
        }

        static bool OtherDanger(HuntableAnimal boar, Transform target) =>
            Object.FindObjectsByType<HuntableAnimal>(FindObjectsSortMode.None).Any(a => a != boar && !a.IsDead &&
                (a.Current == HuntableAnimal.State.Charge || a.Current == HuntableAnimal.State.Cast || a.Current == HuntableAnimal.State.Alert && a.Aggressive) &&
                Vector2.Distance(a.transform.position, target.position) < 9);

        static void Begin(HuntableAnimal boar, Transform target, Vector2 direction, IslandTutorial coach)
        {
            Boar = boar; player = target; line = direction.normalized; origin = boar.transform.position;
            movement = target.GetComponent<PlayerMovement>();
            dashWasOn = movement != null && movement.Dashing;
            side = new Vector2(-line.y, line.x);
            Now = Phase.Waiting; Attempts++; LastResult = "";
            PlayerInputController.ActionsHeld = true;
            string keys = Keys(side) + " / " + Keys(-side);
            coach.Coach(Title, "Giữ hướng sang bên + nhấn Shift để lướt né.", "SHIFT", "Né sang bên: " + keys, new[] { side, -side });
        }

        static void Wait()
        {
            if (Boar == null || player == null) { Cancel(""); return; }
            var k = UnityEngine.InputSystem.Keyboard.current;
            if (k != null && k.escapeKey.wasPressedThisFrame) { Cancel("Đã bỏ qua bài né. Lợn sẽ lùi lại một chút."); return; }
            if (Vector2.Distance(player.position, Boar.transform.position) > 6) { Cancel(""); return; }
            bool on = movement != null && movement.Dashing;
            if (on && !dashWasOn)
            {
                Now = Phase.Dashed;
                PlayerInputController.ActionsHeld = false;
                Object.FindAnyObjectByType<IslandTutorial>()?.EndCoach(0);
            }
            dashWasOn = on;
        }

        static void Succeed()
        {
            var game = GameSession.Instance;
            if (game != null) game.BoarDodgeDone = true;
            LastResult = "success";
            Object.FindAnyObjectByType<IslandTutorial>()?.CoachNote("NÉ THÀNH CÔNG", "Đợi lợn dừng rồi phản công.", 2.6f);
            Reset();
        }

        static void Fail()
        {
            LastResult = "fail";
            Object.FindAnyObjectByType<IslandTutorial>()?.CoachNote("CHƯA NÉ ĐƯỢC", "Né sang bên, đừng lướt thẳng vào lợn.", 2.6f);
            Reset();
        }

        static void Cancel(string why)
        {
            LastResult = "cancel";
            var coach = Object.FindAnyObjectByType<IslandTutorial>();
            if (coach != null) { if (string.IsNullOrEmpty(why)) coach.EndCoach(0); else coach.CoachNote("BÀI NÉ", why, 2f); }
            if (Boar != null) Boar.StopChargeForLesson();
            Reset();
        }

        static void Reset()
        {
            Now = Phase.None; Boar = null; player = null; movement = null;
            PlayerInputController.ActionsHeld = false;
        }

        static string Keys(Vector2 v)
        {
            string y = v.y > .38f ? "W" : v.y < -.38f ? "S" : "", x = v.x > .38f ? "D" : v.x < -.38f ? "A" : "";
            return y.Length > 0 && x.Length > 0 ? y + "+" + x : y + x;
        }
    }
}
