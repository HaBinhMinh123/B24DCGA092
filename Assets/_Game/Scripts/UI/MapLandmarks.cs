using System.Collections.Generic;
using System.Linq;
using MineDemo.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public static class MapLandmarks
    {
        public struct Mark
        {
            public Vector2 position;
            public string name;
            public Color color;
        }

        static readonly Color Home = new Color(.98f, .84f, .42f), Food = new Color(.95f, .55f, .3f), Forge = new Color(.72f, .76f, .82f),
                              Market = new Color(.62f, .86f, .48f), Harbor = new Color(.45f, .74f, .95f), Forest = new Color(.4f, .8f, .45f);

        public static List<Mark> Gather()
        {
            var marks = new List<Mark>();
            void Add(Vector2 p, string name, Color color) { if (marks.All(m => m.name != name)) marks.Add(new Mark { position = p, name = name, color = color }); }
            foreach (var portal in Object.FindObjectsByType<ScenePortal>(FindObjectsSortMode.None))
            {
                switch (portal.Target)
                {
                    case ScenePortal.Destination.Home: Add(portal.transform.position, "Nhà", Home); break;
                    case ScenePortal.Destination.Restaurant: Add(portal.transform.position, "Nhà hàng", Food); break;
                    case ScenePortal.Destination.Hunt: Add(portal.transform.position, "Bìa rừng", Forest); break;
                    case ScenePortal.Destination.Hub: if (portal.gameObject.scene.name == "HuntScene") Add(portal.transform.position, "Về làng", Home); break;
                }
            }
            var smith = Object.FindAnyObjectByType<BlacksmithCounter>();
            if (smith != null) Add(smith.transform.position, "Thợ rèn", Forge);
            var merchant = Object.FindAnyObjectByType<TravelingMerchant>();
            if (merchant != null) Add(merchant.Visual != null ? merchant.Visual.transform.position : merchant.transform.position, "Lái buôn", Market);
            var harbor = Object.FindAnyObjectByType<HarborArrival>();
            if (harbor != null) Add(harbor.LandingPoint, "Bến cảng", Harbor);
            return marks;
        }

        static Sprite dot;
        static Sprite Dot()
        {
            if (dot != null) return dot;
            const int size = 32;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, false) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Map Pin" };
            var px = new Color32[size * size];
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + .5f, y + .5f), new Vector2(size / 2f, size / 2f));
                    px[y * size + x] = new Color(1, 1, 1, Mathf.Clamp01(size / 2f - d));
                }
            tex.SetPixels32(px); tex.Apply(false);
            return dot = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(.5f, .5f), size);
        }

        public static RectTransform Pin(Transform parent, Mark mark, TMP_FontAsset font, float dotSize, float fontSize)
        {
            var root = new GameObject("Pin " + mark.name, typeof(RectTransform)).GetComponent<RectTransform>();
            root.SetParent(parent, false);
            root.anchorMin = root.anchorMax = root.pivot = new Vector2(.5f, .5f); root.sizeDelta = Vector2.zero;
            Image Disc(string name, float diameter, Color color)
            {
                var img = new GameObject(name, typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.rectTransform.SetParent(root, false); img.rectTransform.sizeDelta = Vector2.one * diameter;
                img.sprite = Dot(); img.color = color; img.raycastTarget = false;
                return img;
            }
            Disc("Ring", dotSize + 4, new Color(.12f, .08f, .05f, .95f));
            Disc("Dot", dotSize, mark.color);
            var label = new GameObject("Name", typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TextMeshProUGUI>();
            label.rectTransform.SetParent(root, false);
            label.rectTransform.sizeDelta = new Vector2(fontSize * 9, fontSize * 1.5f);
            label.rectTransform.anchoredPosition = new Vector2(0, -(dotSize * .5f + fontSize * .85f));
            if (font != null) label.font = font;
            label.text = mark.name; label.fontSize = fontSize; label.alignment = TextAlignmentOptions.Center;
            label.color = new Color(1, .96f, .86f); label.raycastTarget = false; label.textWrappingMode = TextWrappingModes.NoWrap;
            label.outlineWidth = .3f; label.outlineColor = new Color32(30, 18, 8, 255);
            return root;
        }
    }
}
