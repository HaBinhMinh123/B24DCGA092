using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace MineDemo.UI
{
    public sealed class MainMenuSettingsUI : MonoBehaviour
    {
        [SerializeField] private Slider masterVolume;
        [SerializeField] private TMP_Text masterVolumeText;
        [SerializeField] private Button reduceMotionButton;
        [SerializeField] private TMP_Text reduceMotionText;
        [SerializeField] private Toggle muteToggle, fullscreenToggle, minimapToggle;
        [SerializeField] private Toggle reduceMotionToggle;
        private SettingsSwitchVisual[] switches;
        [Header("Optional settings categories")]
        [SerializeField] private Button[] sectionButtons;
        [SerializeField] private GameObject[] sections;
        [SerializeField] private TMP_Text sectionTitle;
        private UnityAction[] sectionActions;
        public int CurrentSection { get; private set; }
        private void Awake(){switches=GetComponentsInChildren<SettingsSwitchVisual>(true);}

        private void OnEnable()
        {
            if (masterVolume != null)
            {
                masterVolume.SetValueWithoutNotify(GamePreferences.Volume);
                masterVolume.onValueChanged.AddListener(SetVolume);
            }
            if (reduceMotionButton != null) reduceMotionButton.onClick.AddListener(ToggleReducedMotion);
            if (muteToggle != null) muteToggle.onValueChanged.AddListener(GamePreferences.SetMuted);
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.AddListener(GamePreferences.SetFullscreen);
            if (minimapToggle != null) minimapToggle.onValueChanged.AddListener(GamePreferences.SetHubMap);
            if (reduceMotionToggle != null) reduceMotionToggle.onValueChanged.AddListener(GamePreferences.SetReducedMotion);
            GamePreferences.Changed += Refresh;
            if(sectionButtons!=null&&sections!=null&&sectionButtons.Length==sections.Length)
            {
                sectionActions=new UnityAction[sectionButtons.Length];
                for(int i=0;i<sectionButtons.Length;i++){int index=i;sectionActions[i]=()=>SelectSection(index);sectionButtons[i].onClick.AddListener(sectionActions[i]);}
                SelectSection(0);
            }
            Refresh();
        }

        private void OnDisable()
        {
            if (masterVolume != null) masterVolume.onValueChanged.RemoveListener(SetVolume);
            if (reduceMotionButton != null) reduceMotionButton.onClick.RemoveListener(ToggleReducedMotion);
            if (muteToggle != null) muteToggle.onValueChanged.RemoveListener(GamePreferences.SetMuted);
            if (fullscreenToggle != null) fullscreenToggle.onValueChanged.RemoveListener(GamePreferences.SetFullscreen);
            if (minimapToggle != null) minimapToggle.onValueChanged.RemoveListener(GamePreferences.SetHubMap);
            if (reduceMotionToggle != null) reduceMotionToggle.onValueChanged.RemoveListener(GamePreferences.SetReducedMotion);
            GamePreferences.Changed -= Refresh;
            if(sectionActions!=null)for(int i=0;i<sectionActions.Length;i++)sectionButtons[i].onClick.RemoveListener(sectionActions[i]);
            sectionActions=null;
            GamePreferences.Save();
        }

        private void SetVolume(float value)
        {
            GamePreferences.SetVolume(value);
        }

        private void ToggleReducedMotion()
        {
            GamePreferences.SetReducedMotion(!GamePreferences.ReducedMotion);
        }
        public void SelectSection(int index)
        {
            if(sections==null||index<0||index>=sections.Length)return;
            CurrentSection=index;
            for(int i=0;i<sections.Length;i++)
            {
                sections[i].SetActive(i==index);
                var motion=sectionButtons[i].GetComponent<ButtonHoverEffect>();if(motion!=null)motion.selectedState=i==index;
                foreach(var label in sectionButtons[i].GetComponentsInChildren<TMP_Text>())label.fontStyle=i==index?FontStyles.Bold:FontStyles.Normal;
                sectionButtons[i].interactable=i!=index;
            }
            if(sectionTitle!=null)sectionTitle.text=index==0?"Âm thanh":index==1?"Hiển thị":"Điều khiển";
        }

        private void Refresh()
        {
            if (masterVolume != null) masterVolume.SetValueWithoutNotify(GamePreferences.Volume);
            if (masterVolumeText != null) masterVolumeText.text = Mathf.RoundToInt(GamePreferences.Volume * 100f) + "%";
            if (reduceMotionText != null) reduceMotionText.text = PanelMotion.ReduceMotion ? "BẬT" : "TẮT";
            if (muteToggle != null) muteToggle.SetIsOnWithoutNotify(GamePreferences.Muted);
            if (fullscreenToggle != null) fullscreenToggle.SetIsOnWithoutNotify(GamePreferences.Fullscreen);
            if (minimapToggle != null) minimapToggle.SetIsOnWithoutNotify(GamePreferences.ShowHubMap);
            if (reduceMotionToggle != null) reduceMotionToggle.SetIsOnWithoutNotify(GamePreferences.ReducedMotion);
            if(switches!=null)foreach(var visual in switches)visual.Refresh(true);
        }
    }
}
