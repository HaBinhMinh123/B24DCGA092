using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class WildChickenAnimationEvents : MonoBehaviour
    {
        public int CompletedActions { get; private set; }
        public void AE_ActionEnd() => CompletedActions++;
    }
}
