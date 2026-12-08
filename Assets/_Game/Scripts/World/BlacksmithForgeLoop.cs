using MineDemo.Player;
using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class BlacksmithForgeLoop : MonoBehaviour
    {
        public Animator animator;
        public SpriteRenderer body;
        public SpriteRenderer anvil;
        public string forgeDir = "Left";
        [Min(0)] public float greetRange = 2.4f;
        public string State { get; private set; }
        Transform player;

        void Update()
        {
            if (animator == null) return;
            if (player == null) { var p = FindAnyObjectByType<PlayerMovement>(); if (p != null) player = p.transform; }
            string next = "Forge_" + forgeDir;
            if (player != null)
            {
                Vector2 d = player.position - transform.position;
                if (d.magnitude < greetRange)
                    next = "Idle_" + (Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x > 0 ? "Right" : "Left") : (d.y > 0 ? "Up" : "Down"));
            }
            if (next != State && animator.HasState(0, Animator.StringToHash(next))) { State = next; animator.Play(State, 0, 0); }
        }

        void LateUpdate()
        {
            int order = 1000 - Mathf.RoundToInt(transform.position.y * 100);
            if (body != null) body.sortingOrder = order;
            if (anvil != null) anvil.sortingOrder = order + 1;
        }
    }
}
