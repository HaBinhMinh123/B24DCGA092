using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class HuntingHUDMotion : MonoBehaviour
    {
        [Serializable]
        public sealed class Meter
        {
            public Image fill, trail, sheen;
            public TMP_Text value;
            public Color normalText = Color.white;
            float target, hold, flash;
            bool initialized;

            public void Set(float next, bool animate)
            {
                if (!fill) return;
                if (!initialized || !animate)
                {
                    initialized = true;
                    target = next;
                    fill.fillAmount = next;
                    hold = flash = 0;
                    if (trail) trail.fillAmount = next;
                    if (sheen) SetAlpha(sheen, 0);
                }
                else if (!Mathf.Approximately(next, target))
                {
                    hold = next < target ? .17f : 0;
                    flash = .24f;
                    target = next;
                }
                if (value) value.color = next <= .25f ? new Color32(255, 177, 140, 255) : normalText;
            }

            public void Advance(float delta, bool reduced)
            {
                if (!initialized || !fill) return;
                if (reduced) { Set(target, false); return; }
                fill.fillAmount = Mathf.MoveTowards(fill.fillAmount, target, delta * 4.5f);
                hold = Mathf.Max(0, hold - delta);
                if (trail)
                    trail.fillAmount = hold > 0 ? Mathf.Max(trail.fillAmount, fill.fillAmount)
                        : Mathf.Max(fill.fillAmount, Mathf.MoveTowards(trail.fillAmount, target, delta * 1.8f));
                flash = Mathf.Max(0, flash - delta);
                if (sheen)
                {
                    sheen.fillAmount = fill.fillAmount;
                    SetAlpha(sheen, .34f * flash / .24f);
                }
            }
        }

        public Meter health = new Meter(), energy = new Meter();
        [Serializable]
        public sealed class ResourceMotion
        {
            public Image fill, glow;
            float start, target, progress = 1, highlight = 1;
            bool initialized;

            public void Set(float value, bool animate, bool restart = false)
            {
                if (!fill) return;
                if (!initialized || !animate)
                {
                    initialized = true;
                    start = target = value;
                    progress = highlight = 1;
                    fill.fillAmount = value;
                    if (glow) SetAlpha(glow, 0);
                    return;
                }
                if (!restart && Mathf.Approximately(value, target)) return;
                start = restart ? 0 : fill.fillAmount;
                target = value;
                fill.fillAmount = start;
                progress = 0;
                Accent();
            }

            public void Accent() => highlight = 0;

            public void Advance(float delta, bool reduced)
            {
                progress = reduced ? 1 : Mathf.Min(1, progress + delta / .28f);
                highlight = reduced ? 1 : Mathf.Min(1, highlight + delta / .38f);
                if (initialized && fill) fill.fillAmount = Mathf.Lerp(start, target, Ease(progress));
                if (glow)
                {
                    float attack = Mathf.Clamp01(highlight * 6);
                    SetAlpha(glow, .16f * attack * (1 - highlight));
                }
            }
        }

        public ResourceMotion gold = new ResourceMotion(), xp = new ResourceMotion(), load = new ResourceMotion();
        public HuntingHUDRewardFeedback rewards;
        public CanvasGroup vitalsGroup, mapGroup, dockGroup;
        public Image weapon, swapGlint;
        public TMP_Text weaponStatus;
        public RectTransform previousKey, nextKey;
        bool active, weaponInitialized;
        bool goldInitialized;
        int lastGold, lastLevel;
        float entrance = 1, swap = 1, previous = 1, next = 1;
        Vector2 weaponRest;
        static bool Reduced => MineDemo.UI.PanelMotion.ReduceMotion;

        void OnEnable() => PlayEntrance();
        void OnDisable()
        {
            AdvancePresentation(1);
            if (rewards) rewards.Clear();
            goldInitialized = false;
            lastLevel = 0;
            active = false;
        }
        void Update() => AdvancePresentation(Time.unscaledDeltaTime);

        public void PlayEntrance()
        {
            if (!active && weapon) weaponRest = weapon.rectTransform.anchoredPosition;
            active = true;
            entrance = Reduced ? 1 : 0;
            AdvancePresentation(0);
        }

        public void SetVitals(float healthRatio, float energyRatio)
        {
            health.Set(healthRatio, active && !Reduced);
            energy.Set(energyRatio, active && !Reduced);
        }

        public void SetGold(int value)
        {
            if (goldInitialized && value > lastGold && active)
            {
                if (!Reduced) gold.Accent();
                if (rewards) rewards.AddGold((long)value - lastGold);
            }
            goldInitialized = true;
            lastGold = value;
        }

        public void SetExperience(float ratio, int level)
        {
            bool animate = active && !Reduced && level >= lastLevel;
            bool leveledUp = lastLevel > 0 && level > lastLevel;
            xp.Set(ratio, animate, leveledUp);
            if (leveledUp && active && rewards) rewards.LevelUp(level, level - lastLevel);
            lastLevel = level;
        }

        public void SetLoad(float ratio) => load.Set(ratio, active && !Reduced);

        public void WeaponChanged(bool changed, bool armed, bool unavailable)
        {
            if (weaponStatus)
            {
                weaponStatus.text = unavailable ? "TẠM KHÓA" : armed ? "ĐANG CẦM" : "TAY KHÔNG";
                weaponStatus.color = unavailable ? new Color32(255, 166, 138, 255) : new Color32(219, 194, 147, 255);
            }
            if (weaponInitialized && changed && active && !Reduced) swap = 0;
            weaponInitialized = true;
        }

        public void PulseKey(bool forward)
        {
            if (!active || Reduced) return;
            if (forward) next = 0;
            else previous = 0;
        }

        public void AdvancePresentation(float delta)
        {
            if (!active || delta < 0 || float.IsNaN(delta) || float.IsInfinity(delta)) return;
            bool reduced = Reduced;
            health.Advance(delta, reduced);
            energy.Advance(delta, reduced);
            gold.Advance(delta, reduced);
            xp.Advance(delta, reduced);
            load.Advance(delta, reduced);
            if (rewards) rewards.Advance(delta, reduced);
            entrance = reduced ? 1 : Mathf.Min(1, entrance + delta / .36f);
            Fade(vitalsGroup, entrance * 1.4f);
            Fade(mapGroup, entrance * 1.4f - .19f);
            Fade(dockGroup, entrance * 1.4f - .36f);
            swap = reduced ? 1 : Mathf.Min(1, swap + delta / .25f);
            if (weapon)
            {
                var rect = weapon.rectTransform;
                float lift = Mathf.Sin(swap * Mathf.PI);
                rect.anchoredPosition = weaponRest + new Vector2(0, 5 * lift);
                rect.localScale = Vector3.one * Mathf.Lerp(.86f, 1f, Ease(swap));
            }
            if (swapGlint) SetAlpha(swapGlint, .68f * (1 - swap));
            AnimateKey(previousKey, ref previous, delta, reduced);
            AnimateKey(nextKey, ref next, delta, reduced);
        }

        static void AnimateKey(RectTransform key, ref float time, float delta, bool reduced)
        {
            time = reduced ? 1 : Mathf.Min(1, time + delta / .16f);
            if (key) key.localScale = Vector3.one * Mathf.Lerp(.91f, 1, Ease(time));
        }

        static float Ease(float value) => 1 - Mathf.Pow(1 - Mathf.Clamp01(value), 3);
        static void Fade(CanvasGroup group, float value) { if (group) group.alpha = Ease(value); }
        static void SetAlpha(Image image, float alpha)
        {
            var color = image.color;
            color.a = alpha;
            image.color = color;
        }
    }
}
