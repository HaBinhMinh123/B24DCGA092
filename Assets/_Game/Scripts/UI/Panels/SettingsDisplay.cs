using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class SettingsDisplay : MonoBehaviour
    {
        public Slider volume;
        public TMP_Text volumeLabel;
        public Toggle muted,fullscreen,minimap,reducedMotion;
        public Button[] tabs;
        public GameObject[] sections;
        public Button close;
        public event Action CloseRequested;
        bool bound;
        void OnEnable() => Bind();
        public void Bind()
        {
            if (bound) return;
            bound = true;
            volume.onValueChanged.AddListener(UpdateVolume);close.onClick.AddListener(RequestClose);
            tabs[0].onClick.AddListener(Audio);tabs[1].onClick.AddListener(Display);tabs[2].onClick.AddListener(Controls);
            SelectSection(0);UpdateVolume(volume.value);
        }
        void OnDisable()
        {
            if (!bound) return;
            bound = false;
            volume.onValueChanged.RemoveListener(UpdateVolume);close.onClick.RemoveListener(RequestClose);
            tabs[0].onClick.RemoveListener(Audio);tabs[1].onClick.RemoveListener(Display);tabs[2].onClick.RemoveListener(Controls);
        }
        void Audio()=>SelectSection(0);void Display()=>SelectSection(1);void Controls()=>SelectSection(2);
        void RequestClose()=>WindowMotion.CloseView(gameObject,()=>CloseRequested?.Invoke());
        void UpdateVolume(float value)=>volumeLabel.text=Mathf.RoundToInt(value*100)+"%";
        public void SelectSection(int index)
        {
            for(int i=0;i<sections.Length;i++){sections[i].SetActive(i==index);tabs[i].interactable=i!=index;}
        }
        public void SetValues(float master,bool mute,bool full,bool map,bool reduce)
        {
            volume.SetValueWithoutNotify(Mathf.Clamp01(master));UpdateVolume(volume.value);muted.SetIsOnWithoutNotify(mute);fullscreen.SetIsOnWithoutNotify(full);minimap.SetIsOnWithoutNotify(map);reducedMotion.SetIsOnWithoutNotify(reduce);
            foreach(var badge in GetComponentsInChildren<ToggleBadgeDisplay>(true))badge.Refresh();
        }
    }
}
