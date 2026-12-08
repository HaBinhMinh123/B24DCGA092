using System;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class HuntingHUDIndoorPlate : MonoBehaviour
    {
        [Serializable]
        public struct Placement
        {
            public RectTransform target;
            public Vector2 anchor;
            public Vector2 position;
            public Vector2 size;

            public void Apply(float scale = 1)
            {
                target.anchorMin = target.anchorMax = anchor;
                target.anchoredPosition = position * scale;
                target.sizeDelta = size;
                target.localScale = new Vector3(scale, scale, 1);
            }
        }

        public GameObject minimap, face;
        public GameObject[] outdoorRows;
        public Graphic[] outdoorSurfaces;
        public Placement[] outdoorLayout, indoorLayout;
        bool indoorApplied;
        float appliedScale;

        void LateUpdate() => Refresh();

        public void Refresh()
        {
            bool indoor = !minimap.activeSelf;
            if (!indoor && !indoorApplied) return;
            float available = Mathf.Max(248, ((RectTransform)transform).rect.width * .5f - 224);
            float scale = indoor ? Mathf.Min(1, available / ((RectTransform)face.transform).sizeDelta.x) : 1;
            if (indoorApplied == indoor && Mathf.Approximately(appliedScale, scale)) return;

            indoorApplied = indoor;
            appliedScale = scale;

            face.SetActive(indoor);
            foreach (var row in outdoorRows) row.SetActive(!indoor);
            foreach (var surface in outdoorSurfaces) surface.enabled = !indoor;
            foreach (var placement in indoor ? indoorLayout : outdoorLayout)
                placement.Apply(placement.anchor == Vector2.one ? scale : 1);
        }
    }
}
