using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class AnimalAnimationEvents : MonoBehaviour
    {
        [SerializeField] private HuntableAnimal animal;

        public void AE_ActionEnd()
        {
            if (animal != null) animal.OnActionEnd();
        }
    }
}
