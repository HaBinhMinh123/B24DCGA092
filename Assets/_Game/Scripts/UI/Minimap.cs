using System.Collections.Generic;
using MineDemo.Player;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class Minimap : MonoBehaviour
    {
        public WorldAtlasUI atlas;
        [Min(4)] public float span = 40f;
        RawImage map, fog;
        RectTransform marker, pins;
        Transform player;
        readonly List<(RectTransform pin, Vector2 position)> marks = new List<(RectTransform, Vector2)>();
        float nextFlush;

        public Rect Window { get; private set; }
        public RectTransform Marker => marker;
        public int PinCount => marks.Count;
        public IEnumerable<(RectTransform pin, Vector2 position)> Pins => marks;

        public static Minimap Attach(RawImage target, WorldAtlasUI atlas)
        {
            if (target == null || atlas == null || atlas.View == null) return null;
            var live = target.GetComponent<Minimap>();
            if (live != null) return live;
            live = target.gameObject.AddComponent<Minimap>();
            live.atlas = atlas;
            live.Build();
            return live;
        }

        RectTransform Child(string name)
        {
            var rt = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            rt.SetParent(transform, false);
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            return rt;
        }

        void Build()
        {
            map = GetComponent<RawImage>();
            var view = atlas.View;
            map.texture = (atlas.huntMap ? view.hunt : view.hub).image;
            map.enabled = map.texture != null;
            if (atlas.huntMap)
            {
                fog = Child("Live Fog").gameObject.AddComponent<RawImage>();
                fog.raycastTarget = false;
            }
            pins = Child("Live Pins");
            var font = view.title != null ? view.title.font : null;
            foreach (var mark in MapLandmarks.Gather()) marks.Add((MapLandmarks.Pin(pins, mark, font, 7, 10), mark.position));
            marker = Instantiate(view.marker, transform, false);
            marker.name = "Live Player";
            marker.anchorMin = marker.anchorMax = new Vector2(.5f, .5f);
            float size = Mathf.Max(1, Mathf.Max(view.marker.rect.width, view.marker.rect.height));
            marker.localScale = Vector3.one * (20f / size);
            marker.gameObject.SetActive(true);
            foreach (var g in marker.GetComponentsInChildren<Graphic>(true)) g.raycastTarget = false;
            player = atlas.player != null ? atlas.player : FindAnyObjectByType<PlayerMovement>()?.transform;
            LateUpdate();
        }

        void LateUpdate()
        {
            if (map == null || atlas == null || atlas.View == null || player == null) return;
            var view = atlas.View;
            Rect bounds = (atlas.huntMap ? view.hunt : view.hub).world;
            Vector2 p = player.position;
            Vector2 half = Vector2.one * (span * .5f);
            Vector2 c = new Vector2(
                bounds.width > span ? Mathf.Clamp(p.x, bounds.xMin + half.x, bounds.xMax - half.x) : bounds.center.x,
                bounds.height > span ? Mathf.Clamp(p.y, bounds.yMin + half.y, bounds.yMax - half.y) : bounds.center.y);
            Window = new Rect(c - half, half * 2);
            var uv = new Rect((Window.min - bounds.min) / bounds.size, Window.size / bounds.size);
            map.uvRect = uv;
            if (fog != null)
            {
                if (Time.unscaledTime >= nextFlush) { view.FlushFog(); nextFlush = Time.unscaledTime + .25f; }
                fog.texture = view.fog.texture; fog.enabled = fog.texture != null; fog.uvRect = uv;
            }
            Vector2 area = ((RectTransform)transform).rect.size;
            Vector2 Local(Vector2 w) => (w - Window.center) / Window.size * area;
            marker.anchoredPosition = Local(p);
            marker.localRotation = view.marker.localRotation;
            marker.SetAsLastSibling();
            foreach (var (pin, position) in marks)
            {
                pin.anchoredPosition = Local(position);
                pin.gameObject.SetActive(Window.Contains(position));
            }
        }
    }
}
