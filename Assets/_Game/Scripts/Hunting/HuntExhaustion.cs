using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.World;
using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class HuntExhaustion : MonoBehaviour
    {
        [SerializeField] private SceneFlowDefinition sceneFlow;
        [SerializeField] private PlayerInputController input;
        [SerializeField, Range(.05f, 1)] private float restoredHealth = .4f;
        public bool Exhausted { get; private set; }
        public static bool Active => active > 0;
        private static int active;
        private void OnEnable() { active++; HuntTrip.Begin(); }

        private void Update()
        {
            var game = GameSession.Instance;
            if (Exhausted || game == null || game.Character == null || game.Character.Health > 0) return;
            Exhausted = true;
            if (input != null) input.SetGameplayBlocked(this, true);
            game.Character.SetHealth(game.Character.MaxHealth * restoredHealth);
            if (ScenePortal.BeforeLeavingToHub != null && ScenePortal.BeforeLeavingToHub(GoHome)) return;
            GoHome();
        }

        private void GoHome()
        {
            if (this == null) return;
            if (sceneFlow != null && SceneTransition.TryEnterHub(sceneFlow, HubEntryMode.FromHunt, Finished)) return;
            Finished(false);
        }

        private void Finished(bool success)
        {
            if (success || this == null) return;
            Exhausted = false;
            if (input != null) input.SetGameplayBlocked(this, false);
        }

        private void OnDisable() { active = Mathf.Max(0, active - 1); HuntTrip.End(); if (input != null) input.SetGameplayBlocked(this, false); }
    }
}
