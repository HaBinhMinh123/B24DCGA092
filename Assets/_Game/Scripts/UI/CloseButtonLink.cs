using UnityEngine;
using UnityEngine.UI;
namespace MineDemo.UI
{
    public sealed class CloseButtonLink : MonoBehaviour
    {
        public Button target;
        public void Close() { if(target!=null&&target.IsInteractable())target.onClick.Invoke(); }
    }
}
