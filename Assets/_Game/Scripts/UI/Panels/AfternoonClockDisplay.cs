using TMPro;
using UnityEngine;
using UnityEngine.UI;
using MineDemo.World;

namespace MineDemo.VFX
{
    public sealed class AfternoonClockDisplay : MonoBehaviour
    {
        public HubTimeOfDay source;
        public Text timeLabel;
        public TMP_Text existingClockLabel;
        public Graphic accent;
        public GameObject warningBadge;
        public Image periodIcon;
        public Sprite sunSprite, moonSprite;
        public bool writeTimeText = true;
        [Range(0,24)] public float previewHour = 14;
        public Color normalText = new Color32(240,226,197,255);
        public Color warningText = new Color32(255,142,119,255);
        public Color normalAccent = new Color32(176,141,82,255);
        public Color warningAccent = new Color32(190,65,49,255);
        public bool IsWarning { get; private set; }
        public bool IsNight { get; private set; }
        int displayedMinute = -1;

        void OnEnable() => SetHour(source ? source.Hour : previewHour);
        void LateUpdate() { if(source) SetHour(source.Hour); }
        public void SetHour(float hour)
        {
            if(float.IsNaN(hour) || float.IsInfinity(hour)) return;
            int minute = Mathf.Clamp(Mathf.FloorToInt(Mathf.Repeat(hour,24)*60 + .0001f),0,1439);
            IsWarning = minute >= 15*60;
            IsNight = minute >= 18*60 || minute < 6*60;
            if(periodIcon) periodIcon.sprite = IsNight ? moonSprite : sunSprite;
            var color = IsWarning ? warningText : normalText;
            if(timeLabel) timeLabel.color = color;
            if(existingClockLabel) existingClockLabel.color = color;
            if(accent) accent.color = IsWarning ? warningAccent : normalAccent;
            if(warningBadge) warningBadge.SetActive(IsWarning);
            if(writeTimeText && minute != displayedMinute)
            {
                string value = $"{minute/60:00}:{minute%60:00}";
                if(timeLabel) timeLabel.text = value;
                if(existingClockLabel) existingClockLabel.text = value;
            }
            displayedMinute = minute;
        }
    }
}
