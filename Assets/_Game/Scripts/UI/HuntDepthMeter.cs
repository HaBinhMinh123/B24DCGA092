using TMPro;
using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class HuntDepthMeter : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private TMP_Text label;
        [Tooltip("World X of the forest gate (0 m); depth grows towards -X.")]
        [SerializeField] private float entranceX;
        [SerializeField, Min(.01f)] private float unitsPerMeter = .28f;
        [SerializeField, Min(1)] private float stretchLength = 200;
        [SerializeField] private string[] stretchNames = { "Bìa rừng", "Lùm cây", "Suối cạn", "Khe đá", "Đồi sương" };
        private int shown = -1;

        public int Depth => player == null ? 0 : Mathf.Max(0, Mathf.RoundToInt((entranceX - player.position.x) / unitsPerMeter));
        public string StretchName => stretchNames.Length == 0 ? "" : stretchNames[Mathf.Clamp((int)(Depth / stretchLength), 0, stretchNames.Length - 1)];

        private void LateUpdate()
        {
            HuntTrip.Reached(Depth, StretchName);
            if (label == null) return;
            int rounded = Depth / 10 * 10;
            if (rounded == shown) return;
            shown = rounded;
            label.text = StretchName + "  ·  " + rounded + " m";
        }
    }
}
