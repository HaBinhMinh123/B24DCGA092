using System;
using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class HunterAnimationEvents : MonoBehaviour
    {
        public event Action Hit;
        public event Action Release;
        public event Action ActionEnd;
        public event Action Footstep;
        public void AE_Hit() => Hit?.Invoke();
        public void AE_Release() => Release?.Invoke();
        public void AE_ActionEnd() => ActionEnd?.Invoke();
        public void AE_Footstep() => Footstep?.Invoke();
    }
}
