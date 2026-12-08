using MineDemo.VFX;
using UnityEngine;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class SettingsMenu : MonoBehaviour
    {
        private SettingsDisplay display;
        public SettingsDisplay Display => display != null ? display : display = GetComponentInChildren<SettingsDisplay>(true);

        private void OnEnable()
        {
            var d = Display; if (d == null) return;
            Refresh();
            d.volume.onValueChanged.AddListener(GamePreferences.SetVolume);
            d.muted.onValueChanged.AddListener(GamePreferences.SetMuted);
            d.fullscreen.onValueChanged.AddListener(GamePreferences.SetFullscreen);
            d.minimap.onValueChanged.AddListener(GamePreferences.SetHubMap);
            d.reducedMotion.onValueChanged.AddListener(GamePreferences.SetReducedMotion);
            GamePreferences.Changed += Refresh;
        }

        private void OnDisable()
        {
            var d = Display; if (d == null) return;
            d.volume.onValueChanged.RemoveListener(GamePreferences.SetVolume);
            d.muted.onValueChanged.RemoveListener(GamePreferences.SetMuted);
            d.fullscreen.onValueChanged.RemoveListener(GamePreferences.SetFullscreen);
            d.minimap.onValueChanged.RemoveListener(GamePreferences.SetHubMap);
            d.reducedMotion.onValueChanged.RemoveListener(GamePreferences.SetReducedMotion);
            GamePreferences.Changed -= Refresh;
            GamePreferences.Save();
        }

        private void Refresh() => Display?.SetValues(GamePreferences.Volume, GamePreferences.Muted, GamePreferences.Fullscreen, GamePreferences.ShowHubMap, GamePreferences.ReducedMotion);
    }
}
