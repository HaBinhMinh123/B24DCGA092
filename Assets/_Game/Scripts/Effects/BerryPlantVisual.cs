using UnityEngine;

namespace MineDemo.VFX
{
    public sealed class BerryPlantVisual : MonoBehaviour
    {
        [SerializeField] SpriteRenderer visual;
        [SerializeField] Sprite ready;
        [SerializeField] Sprite harvested;

        public void Configure(SpriteRenderer renderer, Sprite readySprite, Sprite harvestedSprite)
        {
            visual = renderer;
            ready = readySprite;
            harvested = harvestedSprite;
            SetHarvested(false);
        }

        public void SetHarvested(bool value)
        {
            if (visual) visual.sprite = value ? harvested : ready;
        }
    }
}
