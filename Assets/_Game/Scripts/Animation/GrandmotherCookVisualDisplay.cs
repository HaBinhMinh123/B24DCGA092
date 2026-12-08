using UnityEngine;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent, RequireComponent(typeof(Animator), typeof(SpriteRenderer))]
    public sealed class GrandmotherCookVisualDisplay : MonoBehaviour
    {
        public bool Cooking { get; private set; } = true;
        public bool FaceAway { get; private set; }
        Animator animator;
        bool initialized;

        void OnEnable() => initialized = false;
        void OnDisable() => initialized = false;

        public void SetCooking(bool cooking, bool faceAway = false, bool restart = false)
        {
            if (!animator) animator = GetComponent<Animator>();
            if (!animator || !animator.runtimeAnimatorController) return;
            if (initialized && !restart && Cooking == cooking && FaceAway == faceAway) return;
            var name = (cooking ? "Cook_" : "Idle_") + (faceAway ? "Up" : "Down");
            int hash = Animator.StringToHash(name);
            if (!animator.HasState(0, hash)) return;
            float phase = initialized && !restart && Cooking == cooking
                ? Mathf.Repeat(animator.GetCurrentAnimatorStateInfo(0).normalizedTime, 1) : 0;
            animator.Play(hash, 0, phase);
            Cooking = cooking; FaceAway = faceAway; initialized = true;
        }
    }
}
