using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class AnimalVisualAnimationEvents : MonoBehaviour
    {
        public int CompletedActions { get; private set; }
        public void AE_ActionEnd() => CompletedActions++;
    }
}
