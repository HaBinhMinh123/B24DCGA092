using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class ButcherTiming : MonoBehaviour
    {
        public enum PlayState { NormalGameplay, Cutting, Timing, Result }
        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform needle;
        [SerializeField] private Image goodZone, perfectZone;
        [SerializeField] private TMP_Text title, resultText;
        [Header("One revolution, timeout and result hold (seconds)")]
        [SerializeField, Min(.1f)] private float revolutionDuration = 2;
        [SerializeField, Min(.1f)] private float timingDuration = 5;
        [SerializeField, Min(.1f)] private float resultDuration = 1;
        [Header("Zone sizes (their places are rolled for every cut: Good anywhere, Perfect inside Good)")]
        [SerializeField, Range(0, 1)] private float goodSize = .3f;
        [SerializeField, Range(0, 1)] private float perfectSize = .1f;
        [Header("Meat per grade")]
        [SerializeField, Min(1)] private int normalReward = 1;
        [SerializeField, Min(1)] private int goodReward = 2;
        [SerializeField, Min(1)] private int perfectReward = 3;
        [Header("Cutting bar shown above the carcass (world space); the dial opens when it is full")]
        [SerializeField] private Transform cuttingBar;
        [SerializeField] private Transform cuttingFill;
        [SerializeField, Min(.1f)] private float cuttingFillWidth = 1.1f;
        [SerializeField] private Vector2 cuttingBarOffset = new Vector2(0, 1.05f);
        private MineDemo.VFX.ButcherDialDisplay dial;
        private bool hudProgress;
        public bool UsesStyledDial => dial != null;
        public bool DialVisible => dial != null ? dial.gameObject.activeSelf : panel != null && panel.activeSelf;
        public bool CuttingBarVisible => hudProgress ? MineDemo.UI.ScreenFeedback.ProgressVisible : cuttingBar != null && cuttingBar.gameObject.activeSelf;
        public float CuttingFill => hudProgress ? MineDemo.UI.ScreenFeedback.ProgressValue : cuttingFill != null ? cuttingFill.localScale.x / cuttingFillWidth : 0;
        private float ResultHold => dial != null ? Mathf.Max(resultDuration, 1.55f) : resultDuration;

        private HuntableAnimal carcass;
        private PlayerInputController lockedInput;
        private float elapsed;
        private int startedFrame;
        public PlayState State { get; private set; }
        public HuntableAnimal Carcass => carcass;
        public CutTiming.Grade LastGrade { get; private set; }
        public int LastAdded { get; private set; }
        public float Progress { get; private set; }
        public float CutDuration { get; private set; }
        public int KnifeLevel => GameSession.EnsureInstance().Upgrades.GetLevel(UpgradeKind.Knife);
        public float CuttingTimeFor(HuntableAnimal animal) =>
            animal.ButcherSeconds * GameSession.EnsureInstance().Upgrades.GetDefinition(UpgradeKind.Knife).CuttingTimeAtLevel(KnifeLevel);

        private void Awake()
        {
            if (panel != null) panel.SetActive(false); UpdateZones();
            var lib = MineDemo.UI.FeedbackUILibrary.Instance;
            if (lib != null && lib.butcherDial != null)
            {
                dial = Instantiate(lib.butcherDial, transform, false).GetComponent<MineDemo.VFX.ButcherDialDisplay>();
                if (dial != null) { dial.name = "Butcher Dial Window"; dial.Hide(); }
            }
            hudProgress = lib != null && lib.harvestProgress != null;
        }
        private void OnValidate() { perfectSize = Mathf.Min(perfectSize, goodSize); UpdateZones(); }

        public float GoodCenter { get; private set; } = .5f;
        public float PerfectCenter { get; private set; } = .5f;
        public float GoodSize => goodSize;
        public float PerfectSize => Mathf.Min(perfectSize, goodSize);

        public void RollZones()
        {
            float good = goodSize * .5f, perfect = PerfectSize * .5f;
            GoodCenter = Random.Range(good + .15f, 1 - good - .05f);
            PerfectCenter = GoodCenter + Random.Range(-(good - perfect), good - perfect);
        }

        public float PointFor(CutTiming.Grade grade)
        {
            if (grade == CutTiming.Grade.Perfect) return PerfectCenter;
            if (grade == CutTiming.Grade.Normal) return Mathf.Repeat(GoodCenter + .5f, 1);
            float good = goodSize * .5f, perfect = PerfectSize * .5f;
            float below = (PerfectCenter - perfect) - (GoodCenter - good), above = (GoodCenter + good) - (PerfectCenter + perfect);
            return above >= below ? (PerfectCenter + perfect + GoodCenter + good) * .5f : (GoodCenter - good + PerfectCenter - perfect) * .5f;
        }

        private void UpdateZones()
        {
            SetZone(goodZone, goodSize, GoodCenter);
            SetZone(perfectZone, PerfectSize, PerfectCenter);
        }

        private static void SetZone(Image image, float size, float center)
        {
            if (image == null) return;
            image.fillAmount = size;
            image.rectTransform.localRotation = Quaternion.Euler(0, 0, -360 * (center - size * .5f));
        }

        private void PlaceDialZones()
        {
            if (dial == null) return;
            SetZone(dial.goodZone, goodSize, GoodCenter);
            SetZone(dial.perfectZone, PerfectSize, PerfectCenter);
            if (dial.zoneDividers == null || dial.zoneDividers.Length != 4) return;
            float[] edges = { GoodCenter - goodSize * .5f, PerfectCenter - PerfectSize * .5f, PerfectCenter + PerfectSize * .5f, GoodCenter + goodSize * .5f };
            for (int i = 0; i < 4; i++)
            {
                float a = edges[i] * Mathf.PI * 2;
                dial.zoneDividers[i].anchoredPosition = new Vector2(Mathf.Sin(a) * 85, 15 + Mathf.Cos(a) * 85);
                dial.zoneDividers[i].localRotation = Quaternion.Euler(0, 0, -edges[i] * 360);
            }
        }

        public bool Begin(HuntableAnimal target, PlayerInputController input)
        {
            if (State != PlayState.NormalGameplay || target == null || !target.IsDead || target.Butchered || input == null || input.GameplayBlocked) return false;
            if (Time.frameCount <= cancelledFrame + 1) return false;
            if (HuntingBow.HeldBroken) return false;
            if (!PlayerStamina.TrySpend(PlayerStamina.Action.Butcher)) return false;
            knife = HuntingBow.HeldWeapon;
            carcass = target; lockedInput = input;
            State = PlayState.Cutting;
            elapsed = Progress = 0;
            CutDuration = CuttingTimeFor(target);
            startedFrame = Time.frameCount;
            input.SetGameplayBlocked(this, true);
            panel.SetActive(false);
            SetCuttingBar(0);
            return true;
        }

        void SetCuttingBar(float fill)
        {
            if (hudProgress)
            {
                bool on = State == PlayState.Cutting && carcass != null;
                var at = on && lockedInput != null ? MineDemo.UI.ScreenFeedback.Head(lockedInput.transform) : on ? carcass.transform.position : Vector3.zero;
                if (!on) { MineDemo.UI.ScreenFeedback.HideProgress(); if (cuttingBar != null) cuttingBar.gameObject.SetActive(false); return; }
                if (!MineDemo.UI.ScreenFeedback.ProgressVisible || MineDemo.UI.ScreenFeedback.ProgressLabel != "Đang xẻ thịt…") MineDemo.UI.ScreenFeedback.ShowProgress("Đang xẻ thịt…", at);
                MineDemo.UI.ScreenFeedback.SetProgress(fill, at);
                return;
            }
            if (cuttingBar == null) return;
            bool show = State == PlayState.Cutting && carcass != null;
            cuttingBar.gameObject.SetActive(show);
            if (!show) return;
            cuttingBar.position = (Vector2)carcass.transform.position + cuttingBarOffset;
            if (cuttingFill != null) cuttingFill.localScale = new Vector3(cuttingFillWidth * Mathf.Clamp01(fill), cuttingFill.localScale.y, 1);
        }

        void SetZones(bool visible) { if (goodZone != null) goodZone.enabled = visible; if (perfectZone != null) perfectZone.enabled = visible; }

        private ResourceDefinition knife;
        public const int KnifeWearPerCarcass = 1;

        void StartTiming()
        {
            State = PlayState.Timing;
            if (knife != null) GameSession.EnsureInstance().Wear.Use(knife, KnifeWearPerCarcass);
            elapsed = Progress = 0;
            startedFrame = Time.frameCount;
            title.text = carcass.DisplayName.ToUpperInvariant() + " · NHÁT CUỐI";
            resultText.text = "SPACE · Chốt kim\nNORMAL ×" + RewardFor(CutTiming.Grade.Normal) +
                "   GOOD ×" + RewardFor(CutTiming.Grade.Good) + "   PERFECT ×" + RewardFor(CutTiming.Grade.Perfect);
            needle.localRotation = Quaternion.identity;
            SetZones(true);
            RollZones();
            UpdateZones();
            SetCuttingBar(0);
            if (dial != null) { dial.Begin(carcass.DisplayName.ToUpperInvariant() + " · NHÁT CUỐI", goodSize, PerfectSize); PlaceDialZones(); }
            else panel.SetActive(true);
        }

        private void Update()
        {
            if (State == PlayState.NormalGameplay) return;
            if (State != PlayState.Result && carcass == null) { Finish(); return; }
            elapsed += Time.deltaTime;
            if (State == PlayState.Cutting)
            {
                SetCuttingBar(elapsed / CutDuration);
                var keys = Keyboard.current;
                if (keys != null && Time.frameCount > startedFrame && (keys.fKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame)) { CancelCutting(); return; }
                if (elapsed >= CutDuration) StartTiming();
                return;
            }
            if (State == PlayState.Result)
            {
                if (elapsed >= ResultHold) Finish();
                return;
            }
            Progress = Mathf.Repeat(elapsed / Mathf.Max(.1f, revolutionDuration), 1);
            needle.localRotation = Quaternion.Euler(0, 0, -360 * Progress);
            if (dial != null) dial.SetNeedle(Progress);
            if (elapsed >= timingDuration) Resolve(CutTiming.Grade.Normal);
            else if (Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame) Confirm();
        }

        public bool CancelCutting()
        {
            if (State != PlayState.Cutting) return false;
            Cancelled++; cancelledFrame = Time.frameCount;
            Finish();
            return true;
        }
        public int Cancelled { get; private set; }
        private int cancelledFrame = -10;

        public CutTiming.Grade Evaluate(float progress)
        {
            float Off(float center) { float d = Mathf.Abs(Mathf.Repeat(progress, 1) - Mathf.Repeat(center, 1)); return Mathf.Min(d, 1 - d); }
            if (Off(PerfectCenter) <= PerfectSize * .5f) return CutTiming.Grade.Perfect;
            return Off(GoodCenter) <= goodSize * .5f ? CutTiming.Grade.Good : CutTiming.Grade.Normal;
        }

        public int RewardFor(CutTiming.Grade grade) => carcass != null ? carcass.MeatFor(grade) :
            Mathf.Max(1, grade == CutTiming.Grade.Perfect ? perfectReward : grade == CutTiming.Grade.Good ? goodReward : normalReward);

        public bool Confirm()
        {
            if (State != PlayState.Timing || Time.frameCount <= startedFrame) return false;
            Resolve(Evaluate(Progress));
            return true;
        }

        public bool ConfirmAt(float progress)
        {
            if (State != PlayState.Timing) return false;
            Progress = Mathf.Repeat(progress, 1);
            Resolve(Evaluate(Progress));
            return true;
        }

        private void Resolve(CutTiming.Grade grade)
        {
            if (State != PlayState.Timing || carcass == null) { Finish(); return; }
            State = PlayState.Result;
            LastGrade = grade;
            elapsed = 0;
            int amount = RewardFor(grade);
            string meatName = carcass.Meat != null ? carcass.Meat.DisplayName.ToUpperInvariant() : "THỊT";
            LastAdded = carcass.CompleteButcher(amount, out int dropped);
            if (dial != null) dial.Resolve((MineDemo.VFX.ButcherDialDisplay.Grade)(int)grade);
            CharacterLevel.Award(carcass.CutXp);
            carcass = null;
            resultText.text = grade.ToString().ToUpperInvariant() + "  ·  " + amount + " " + meatName +
                (dropped > 0 ? "\nBalo đầy: " + dropped + " để lại trên đất" : "\nĐã cho vào balo");
        }

        private void Finish()
        {
            State = PlayState.NormalGameplay;
            carcass = null;
            SetCuttingBar(0);
            if (panel != null) panel.SetActive(false);
            if (dial != null) dial.Hide();
            if (lockedInput != null) lockedInput.SetGameplayBlocked(this, false);
            lockedInput = null;
        }

        private void OnDisable()
        {
            if (State != PlayState.NormalGameplay) Finish();
        }
    }
}
