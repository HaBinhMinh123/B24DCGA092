using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public sealed class GameplayHelpUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button toggleButton,closeButton;
        public Button ToggleButton=>toggleButton;
        private bool closing;
        public bool IsOpen=>panel!=null&&panel.activeSelf;
        private void OnEnable()
        {
            toggleButton.onClick.AddListener(Toggle);closeButton.onClick.AddListener(Hide);
            GamePreferences.Changed+=Refresh;Refresh();
        }
        private void OnDisable()
        {
            toggleButton.onClick.RemoveListener(Toggle);closeButton.onClick.RemoveListener(Hide);
            GamePreferences.Changed-=Refresh;
        }
        public void Toggle()=>GamePreferences.SetControls(!GamePreferences.ShowControls);
        public void Hide()=>GamePreferences.SetControls(false);
        private void Refresh()
        {
            if(GamePreferences.ShowControls)
            {if(!panel.activeSelf)panel.SetActive(true);else if(closing)panel.GetComponent<PanelMotion>()?.Show();closing=false;}
            else if(panel.activeSelf&&!closing)
            {
                closing=true;
                void Done(){closing=false;if(!GamePreferences.ShowControls)panel.SetActive(false);}
                var motion=panel.GetComponent<PanelMotion>();if(motion!=null)motion.Hide(Done);else Done();
            }
        }
    }
}
