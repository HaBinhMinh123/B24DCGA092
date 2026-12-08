using TMPro;
using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class CharacterLevelUpBanner : MonoBehaviour
    {
        public CanvasGroup group;
        public RectTransform plate;
        public TMP_Text levelLabel, pointsLabel;
        public const float Lifetime = 2.6f;
        float age = Lifetime;
        public bool IsPlaying => age < Lifetime;

        public void Show(int level, int gainedPoints)
        {
            gameObject.SetActive(true);
            levelLabel.text = "LÊN CẤP " + Mathf.Max(1, level);
            pointsLabel.text = gainedPoints > 0 ? $"+{gainedPoints} điểm chỉ số" : "Cấp nhân vật đã tăng";
            age = 0;
            Advance(0);
        }

        void Update() => Advance(Time.unscaledDeltaTime);

        public void Advance(float delta)
        {
            if (!IsPlaying || delta < 0 || float.IsNaN(delta) || float.IsInfinity(delta)) return;
            age = Mathf.Min(Lifetime, age + delta);
            float enter = Mathf.Clamp01(age / .24f);
            group.alpha = enter * (1 - Mathf.Clamp01((age - 2.1f) / .5f));
            float scale = MineDemo.UI.PanelMotion.ReduceMotion ? 1 : Mathf.Lerp(.88f, 1, 1 - Mathf.Pow(1 - enter, 3));
            plate.localScale = Vector3.one * scale;
        }
    }
}
