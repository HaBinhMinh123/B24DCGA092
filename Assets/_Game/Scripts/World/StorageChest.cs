using System.Collections;
using MineDemo.Interaction;
using MineDemo.UI;
using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class StorageChest : MonoBehaviour, IInteractable
    {
        public enum Kind { Home, Pantry }
        [SerializeField] private Kind kind;
        [SerializeField] private ChestUI ui;
        [Header("Lid (optional)")]
        [SerializeField] private SpriteRenderer visual;
        [SerializeField] private Sprite closedSprite, openSprite;
        [SerializeField, Min(.05f)] private float hopSeconds = .22f;
        private Coroutine hop;

        public Kind Type => kind;
        public bool LidOpen { get; private set; }
        public string InteractionPrompt => kind == Kind.Home ? "[F] Mở rương đồ" : "[F] Mở kho thực phẩm";

        private void Awake() { if (visual != null && closedSprite != null) visual.sprite = closedSprite; }
        private void OnEnable() { if (ui != null) ui.Closed += CloseLid; }
        private void OnDisable() { if (ui != null) ui.Closed -= CloseLid; }

        public void Interact(GameObject interactor)
        {
            if (ui == null) return;
            if (kind == Kind.Home) ui.ShowHome(); else ui.ShowPantry();
            if (ui.IsOpen) SetLid(true);
        }

        private void CloseLid() => SetLid(false);

        private void SetLid(bool open)
        {
            if (LidOpen == open) return;
            LidOpen = open;
            if (visual == null || closedSprite == null || openSprite == null) return;
            if (hop != null) StopCoroutine(hop);
            hop = StartCoroutine(Hop(open ? openSprite : closedSprite));
        }

        private IEnumerator Hop(Sprite next)
        {
            var t = visual.transform; var rest = Vector3.one;
            for (float e = 0, half = hopSeconds * .4f; e < half; e += Time.unscaledDeltaTime) { float k = e / half; t.localScale = new Vector3(1 + .08f * k, 1 - .1f * k, 1); yield return null; }
            visual.sprite = next;
            for (float e = 0, rise = hopSeconds * .6f; e < rise; e += Time.unscaledDeltaTime)
            {
                float k = e / rise, s = Mathf.Sin(k * Mathf.PI);
                t.localScale = Vector3.Lerp(new Vector3(1.08f, .9f, 1), rest, k) + new Vector3(-.04f, .08f, 0) * s;
                yield return null;
            }
            t.localScale = rest; hop = null;
        }
    }
}
