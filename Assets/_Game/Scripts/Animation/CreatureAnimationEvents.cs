using System;
using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class CreatureAnimationEvents : MonoBehaviour
    {
        public event Action Hit, Release, ActionEnd, Footstep;
        public void AE_Hit() => Hit?.Invoke();
        public void AE_Release() => Release?.Invoke();
        public void AE_ActionEnd() => ActionEnd?.Invoke();
        public void AE_Footstep() => Footstep?.Invoke();
    }
}
