using MineDemo.Progression;
using MineDemo.UI;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    [DisallowMultipleComponent]
    [RequireComponent(typeof(HuntingHUDDisplay))]
    public sealed class CharacterUpgradePresenter : MonoBehaviour
    {
        [SerializeField] CharacterUpgradeDisplay panelPrefab;

        readonly CharacterUpgradeDisplay.AttributeSnapshot[] attributes = new CharacterUpgradeDisplay.AttributeSnapshot[5];
        CharacterStatsUI stats;
        CanvasGroup legacyView;
        RectTransform overlay, panelSlot;
        CharacterUpgradeDisplay view;
        WindowMotion motion;
        CharacterLevel level;
        bool visible;

        void LateUpdate()
        {
            if (!stats) TryGetComponent(out stats);
            var current = GameSession.Instance ? GameSession.Instance.Level : null;
            if (!stats || !stats.IsOpen || current == null)
            {
                ClosePresentation();
                return;
            }

            if (!view && !CreateView()) return;
            FitPanel();
            if (visible && ReferenceEquals(level, current)) return;

            Unsubscribe();
            level = current;
            level.Changed += Refresh;
            Refresh();
            if (visible) return;

            visible = true;
            legacyView.alpha = 0;
            legacyView.blocksRaycasts = false;
            legacyView.interactable = false;
            overlay.SetAsLastSibling();
            overlay.gameObject.SetActive(true);
            motion.Show();
        }

        bool CreateView()
        {
            var original = transform.Find("CharacterStatsWindow");
            if (!panelPrefab || !original) return false;

            legacyView = original.gameObject.AddComponent<CanvasGroup>();
            var backdrop = new GameObject("Character upgrade overlay", typeof(RectTransform), typeof(Image));
            backdrop.layer = gameObject.layer;
            backdrop.SetActive(false);
            overlay = (RectTransform)backdrop.transform;
            overlay.SetParent(transform, false);
            overlay.anchorMin = Vector2.zero;
            overlay.anchorMax = Vector2.one;
            overlay.offsetMin = overlay.offsetMax = Vector2.zero;
            backdrop.GetComponent<Image>().color = new Color32(20, 17, 13, 157);

            panelSlot = (RectTransform)new GameObject("Character upgrade layout", typeof(RectTransform)).transform;
            panelSlot.gameObject.layer = gameObject.layer;
            panelSlot.SetParent(overlay, false);
            panelSlot.anchorMin = panelSlot.anchorMax = new Vector2(.5f, .5f);
            panelSlot.anchoredPosition = Vector2.zero;
            view = Instantiate(panelPrefab, panelSlot, false);
            motion = view.GetComponent<WindowMotion>();
            motion.autoShow = false;
            view.SpendRequested += Spend;
            view.CloseRequested += RequestClose;
            return true;
        }

        void FitPanel()
        {
            Vector2 available = overlay.rect.size;
            Vector2 size = motion.content.rect.size;
            float scale = Mathf.Min(1, (available.x - 24) / size.x, (available.y - 24) / size.y);
            if (scale > 0) panelSlot.localScale = new Vector3(scale, scale, 1);
        }

        void Refresh()
        {
            SetAttribute(CharacterLevel.Attribute.Vitality, level.HealthBonus, CharacterLevel.HealthPerVitality);
            SetAttribute(CharacterLevel.Attribute.Endurance, level.EnergyBonus, CharacterLevel.EnergyPerEndurance);
            SetAttribute(CharacterLevel.Attribute.Strength, (level.DamageMultiplier - 1) * 100, CharacterLevel.DamagePerStrength * 100);
            SetAttribute(CharacterLevel.Attribute.Defense, level.DefenseReduction * 100, CharacterLevel.DefensePerPoint * 100, 60);
            SetAttribute(CharacterLevel.Attribute.Capacity, level.CarryBonus, CharacterLevel.CarryPerCapacity);
            view.SetSnapshot(level.Level, level.Xp, level.XpToNext, level.UnspentPoints, attributes, level.Level >= CharacterLevel.MaxLevel);
        }

        void SetAttribute(CharacterLevel.Attribute attribute, float current, float gain, float limit = float.PositiveInfinity)
        {
            attributes[(int)attribute] = new CharacterUpgradeDisplay.AttributeSnapshot
            {
                invested = level.Points(attribute),
                current = current,
                next = Mathf.Min(current + gain, limit)
            };
        }

        void Spend(CharacterUpgradeDisplay.Attribute attribute)
        {
            bool accepted = stats && stats.IsOpen && stats.Spend((CharacterLevel.Attribute)attribute);
            view.ResolveSpend(accepted);
        }

        void RequestClose()
        {
            if (stats) stats.SetOpen(false);
            ClosePresentation();
            overlay.gameObject.SetActive(false);
        }

        void ClosePresentation()
        {
            if (!visible) return;
            visible = false;
            Unsubscribe();
            RestoreLegacy();
            if (motion.IsClosing)
            {
                if (!motion.IsRunning) overlay.gameObject.SetActive(false);
                return;
            }
            motion.Hide(() => overlay.gameObject.SetActive(false));
        }

        void RestoreLegacy()
        {
            if (!legacyView) return;
            legacyView.alpha = 1;
            legacyView.blocksRaycasts = true;
            legacyView.interactable = true;
        }

        void Unsubscribe()
        {
            if (level != null) level.Changed -= Refresh;
            level = null;
        }

        void OnDisable()
        {
            visible = false;
            Unsubscribe();
            RestoreLegacy();
            if (overlay) overlay.gameObject.SetActive(false);
        }
    }
}
