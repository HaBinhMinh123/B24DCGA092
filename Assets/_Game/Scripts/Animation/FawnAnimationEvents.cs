using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class FawnAnimationEvents : MonoBehaviour
    {
        public int CompletedActions { get; private set; }
        public void AE_ActionEnd() => CompletedActions++;
    }
}
