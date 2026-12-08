using System;
using MineDemo.Player;
using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnityEngine.InputSystem;
using MineDemo.UI;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class HubTimeOfDay : MonoBehaviour
    {
        [Serializable] public sealed class AccentLight
        {
            public Light2D light;
            public HubPropMotion flickerOwner;
            [Min(0)] public float dayIntensity=.1f;
            [Min(0)] public float nightIntensity=.65f;
        }
        [SerializeField] private Light2D globalLight;
        [SerializeField] private PlayerInputController playerInput;
        [SerializeField] private TMP_Text clockText;
        [SerializeField, Min(30)] private float dayDurationSeconds=720;
        [SerializeField, Range(0,24)] private float startingHour=8;
        [SerializeField] private bool pauseWithUI=true;
        [SerializeField] private Gradient ambientColor;
        [SerializeField] private AnimationCurve ambientIntensity;
        [SerializeField] private AnimationCurve nightLightBlend;
        [SerializeField, Range(.05f,.4f)] private float minimumAmbientIntensity=.18f;
        [SerializeField] private AccentLight[] accentLights=Array.Empty<AccentLight>();
        [SerializeField] private HubSunlight sunlight;
        [Header("Clock presentation and test controls")]
        [SerializeField] private TMP_Text dayText,testTimeText;
        [SerializeField] private GameObject sunIcon,moonIcon;
        [SerializeField] private bool enableTimeTesting=true;
        [SerializeField] private GameObject timeControlPanel;
        [SerializeField] private Button timeControlButton,timeCloseButton,previousDayButton,nextDayButton;
        [SerializeField] private Slider testHourSlider;
        [SerializeField] private Toggle freezeClockToggle;
        private GameSession game;
        private int displayedMinute=-1;
        private int displayedDay=-1;
        private int displayedTestMinute=-1,displayedTestDay=-1;
        private bool testPanelOpen,closingTestPanel,clockFrozen;
        private float previousTimeScale=1;
        private GameObject previousSelection;
        private double AbsoluteHours=>startingHour+(game!=null?game.HubElapsedSeconds:0)/Math.Max(30,dayDurationSeconds)*24;
        public float Hour => (float)((AbsoluteHours%24+24)%24);
        public int Day => (int)Math.Clamp(Math.Floor(AbsoluteHours/24)+1,1,9999);
        private double LastMinuteOfDay=>((Day*24d-1/60d)-startingHour)/24*Math.Max(30,dayDurationSeconds);
        public bool WaitingForSleep=>game!=null&&game.HubElapsedSeconds>=LastMinuteOfDay-.001;
        public bool IsTimeControlOpen=>testPanelOpen;
        public bool ClockFrozen=>clockFrozen;
        public float DayDurationSeconds => dayDurationSeconds;
        public float StartingHour => startingHour;
        public float AmbientIntensity => globalLight != null ? globalLight.intensity : 0;
        public float TotalEnvironmentIntensity=>AmbientIntensity+(sunlight!=null?sunlight.SunIntensity:0);
        public string Period => NameOfPeriod(Hour);
        public static string NameOfPeriod(float hour) => hour>=6 && hour<11 ? "SÁNG" : hour>=11 && hour<15 ? "TRƯA" : hour>=15 && hour<19 ? "CHIỀU" : "TỐI";
        private void Awake() { game=GameSession.EnsureInstance();if(timeControlPanel!=null)timeControlPanel.SetActive(false);ApplyHour(Hour); }
        private void OnEnable()
        {
            if(timeControlButton!=null)timeControlButton.onClick.AddListener(OpenTimeControl);
            if(timeCloseButton!=null)timeCloseButton.onClick.AddListener(CloseTimeControl);
            if(previousDayButton!=null)previousDayButton.onClick.AddListener(PreviousDay);
            if(nextDayButton!=null)nextDayButton.onClick.AddListener(NextDay);
            if(testHourSlider!=null)testHourSlider.onValueChanged.AddListener(ScrubHour);
            if(freezeClockToggle!=null)freezeClockToggle.onValueChanged.AddListener(SetFrozen);
        }
        private void OnDisable()
        {
            if(timeControlButton!=null)timeControlButton.onClick.RemoveListener(OpenTimeControl);
            if(timeCloseButton!=null)timeCloseButton.onClick.RemoveListener(CloseTimeControl);
            if(previousDayButton!=null)previousDayButton.onClick.RemoveListener(PreviousDay);
            if(nextDayButton!=null)nextDayButton.onClick.RemoveListener(NextDay);
            if(testHourSlider!=null)testHourSlider.onValueChanged.RemoveListener(ScrubHour);
            if(freezeClockToggle!=null)freezeClockToggle.onValueChanged.RemoveListener(SetFrozen);
            if(testPanelOpen)FinishCloseTimeControl();
        }
        private void Update()
        {
            if (game == null) return;
            if(testPanelOpen&&Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)CloseTimeControl();
            if (!clockFrozen&&!testPanelOpen&&!SceneTransition.IsLoading && (!pauseWithUI || playerInput == null || !playerInput.GameplayBlocked))
            {
                double step=Math.Min(Time.deltaTime,LastMinuteOfDay-game.HubElapsedSeconds);
                if(step>0)game.AdvanceHubTime(step);
            }
            ApplyHour(Hour);
            if(timeControlButton!=null)timeControlButton.interactable=enableTimeTesting&&!SceneTransition.IsLoading&&(playerInput==null||!playerInput.GameplayBlocked);
        }
        public void ApplyHour(float hour)
        {
            hour=Mathf.Repeat(hour,24);float t=hour/24;
            if(sunlight!=null)sunlight.ApplyHour(hour);
            if (globalLight != null)
            {var color=ambientColor.Evaluate(t);float intensity=Mathf.Max(minimumAmbientIntensity,ambientIntensity.Evaluate(hour));globalLight.color=sunlight!=null?sunlight.AmbientColor(color):color;globalLight.intensity=intensity*(sunlight!=null?sunlight.AmbientFraction:1);if(sunlight!=null)sunlight.SetLighting(color,intensity);}
            float blend=Mathf.Clamp01(nightLightBlend.Evaluate(hour));
            foreach (var accent in accentLights)
            {
                if (accent.light == null) continue;
                float intensity=Mathf.Lerp(accent.dayIntensity,accent.nightIntensity,blend);
                if (accent.flickerOwner != null) accent.flickerOwner.lightIntensity=intensity;
                if (!Application.isPlaying || accent.flickerOwner == null) accent.light.intensity=intensity;
            }
            int minute=Mathf.FloorToInt(hour*60);
            if (clockText != null && minute!=displayedMinute)
            {displayedMinute=minute;clockText.text=$"{minute/60:00}:{minute%60:00}  ·  {NameOfPeriod(hour)}";}
            int day=Day;if(dayText!=null&&day!=displayedDay){displayedDay=day;dayText.text=$"NGÀY {day:00}";}
            bool daytime=hour>=6&&hour<19;
            if(sunIcon!=null&&sunIcon.activeSelf!=daytime)sunIcon.SetActive(daytime);
            if(moonIcon!=null&&moonIcon.activeSelf==daytime)moonIcon.SetActive(!daytime);
            if(testPanelOpen)RefreshTestControl();
        }
        public void OpenTimeControl()
        {
            if(!enableTimeTesting||testPanelOpen||closingTestPanel||timeControlPanel==null||SceneTransition.IsLoading||(playerInput!=null&&playerInput.GameplayBlocked))return;
            testPanelOpen=true;previousTimeScale=Time.timeScale;Time.timeScale=0;playerInput?.SetGameplayBlocked(this,true);
            previousSelection=UnityEngine.EventSystems.EventSystem.current!=null?UnityEngine.EventSystems.EventSystem.current.currentSelectedGameObject:null;
            timeControlPanel.SetActive(true);timeControlPanel.transform.SetAsLastSibling();RefreshTestControl();timeCloseButton?.Select();
        }
        public void CloseTimeControl()
        {
            if(!testPanelOpen||closingTestPanel)return;closingTestPanel=true;
            var motion=timeControlPanel.GetComponent<PanelMotion>();if(motion!=null)motion.Hide(FinishCloseTimeControl);else FinishCloseTimeControl();
        }
        private void FinishCloseTimeControl()
        {
            if(timeControlPanel!=null)timeControlPanel.SetActive(false);
            if(testPanelOpen){Time.timeScale=previousTimeScale;playerInput?.SetGameplayBlocked(this,false);}
            testPanelOpen=closingTestPanel=false;
            var events=UnityEngine.EventSystems.EventSystem.current;if(events!=null)events.SetSelectedGameObject(previousSelection!=null&&previousSelection.activeInHierarchy?previousSelection:null);previousSelection=null;
        }
        public bool SetTestTime(int day,float hour)
        {
            if(!enableTimeTesting||game==null||SceneTransition.IsLoading||day<1||day>9999||float.IsNaN(hour)||float.IsInfinity(hour)||hour<0||hour>=24||(playerInput!=null&&playerInput.GameplayBlocked&&!testPanelOpen))return false;
            double offset=(((day-1)*24d+hour)-startingHour)/24*Math.Max(30,dayDurationSeconds);
            if(!game.SetHubTimeForTesting(offset))return false;ApplyHour(Hour);return true;
        }
        private void ScrubHour(float hour){if(testPanelOpen&&!closingTestPanel)SetTestTime(Day,hour);}
        private void PreviousDay(){if(testPanelOpen&&!closingTestPanel)SetTestTime(Day-1,Hour);}
        private void NextDay(){if(testPanelOpen&&!closingTestPanel)SetTestTime(Day+1,Hour);}
        private void SetFrozen(bool frozen){clockFrozen=frozen;}
        private void RefreshTestControl()
        {
            if(testHourSlider!=null)testHourSlider.SetValueWithoutNotify(Hour);
            if(freezeClockToggle!=null)freezeClockToggle.SetIsOnWithoutNotify(clockFrozen);
            if(previousDayButton!=null)previousDayButton.interactable=Day>1;
            if(nextDayButton!=null)nextDayButton.interactable=Day<9999;
            int minutes=Mathf.FloorToInt(Hour*60),day=Day;
            if(testTimeText!=null&&(minutes!=displayedTestMinute||day!=displayedTestDay)){displayedTestMinute=minutes;displayedTestDay=day;testTimeText.text=$"Ngày {day:00}  ·  {minutes/60:00}:{minutes%60:00}";}
        }
    }
}
