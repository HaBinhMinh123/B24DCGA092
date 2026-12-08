using System;
using System.Globalization;
using MineDemo.Player;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class HuntingHUDRewardFeedback : MonoBehaviour
    {
        [Serializable]
        public sealed class Popup
        {
            public CanvasGroup group;
            public TMP_Text number;
            public RectTransform badge;
            public Image[] glints;
            public float hold;
            float age;
            bool playing;

            public bool IsPlaying => playing;

            public void Play()
            {
                age = 0;
                playing = true;
                Advance(0, MineDemo.UI.PanelMotion.ReduceMotion);
            }

            public void Advance(float delta, bool reduced)
            {
                if (!playing) return;
                age += delta;
                if (age >= hold + .28f) { Clear(); return; }
                group.alpha = Mathf.Lerp(1, 0, Mathf.Clamp01((age - hold) / .28f));
                float pulse = reduced ? 0 : Mathf.Sin(Mathf.Clamp01(age / .4f) * Mathf.PI);
                badge.localScale = Vector3.one * (1 + .19f * pulse);
                for (int i = 0; i < glints.Length; i++)
                {
                    float flash = reduced ? 0 : Mathf.Sin(Mathf.Clamp01((age - i * .045f) / .44f) * Mathf.PI);
                    var glint = glints[i];
                    var color = glint.color;
                    color.a = flash;
                    glint.color = color;
                    glint.rectTransform.localScale = Vector3.one * Mathf.Lerp(.45f, 1, flash);
                }
            }

            public void Clear()
            {
                playing = false;
                group.alpha = 0;
                badge.localScale = Vector3.one;
            }
        }

        public Popup gold;
        public RectTransform lane;
        public GameObject minimap;
        public CharacterLevelUpEffect levelPrefab;
        public HunterCharacterAnimator levelTarget;
        public CharacterLevelUpEffect ActiveLevelEffect { get; private set; }
        long goldGained;
        int pointsGained;
        static readonly CultureInfo Vietnamese = CultureInfo.GetCultureInfo("vi-VN");

        public void AddGold(long delta)
        {
            if (delta <= 0) return;
            goldGained = gold.IsPlaying ? goldGained + delta : delta;
            gold.number.text = "+" + goldGained.ToString("N0", Vietnamese) + " vàng";
            gold.Play();
        }

        public void LevelUp(int newLevel, int points)
        {
            if (!levelTarget && Application.isPlaying)
            {
                foreach (var player in FindObjectsByType<HunterCharacterAnimator>(FindObjectsSortMode.None))
                {
                    if (player.gameObject.scene != gameObject.scene || !player.TryGetComponent<PlayerMovement>(out _)) continue;
                    levelTarget = player;
                    break;
                }
            }
            if (!levelTarget || !levelTarget.visual || !levelPrefab) return;
            if (!ActiveLevelEffect) ActiveLevelEffect = Instantiate(levelPrefab, levelTarget.transform);
            pointsGained = ActiveLevelEffect.IsPlaying ? pointsGained + points : points;
            ActiveLevelEffect.PlayOn(levelTarget.transform, levelTarget.visual, newLevel, pointsGained);
        }

        public void Advance(float delta, bool reduced)
        {
            if (!gold.IsPlaying) return;
            lane.anchoredPosition = new Vector2(-18, minimap.activeSelf ? -213 : -112);
            gold.Advance(delta, reduced);
        }

        public void Clear()
        {
            gold.Clear();
            if (ActiveLevelEffect) ActiveLevelEffect.Stop();
        }

        void OnDestroy()
        {
            if (ActiveLevelEffect) Destroy(ActiveLevelEffect.gameObject);
        }
    }
}
