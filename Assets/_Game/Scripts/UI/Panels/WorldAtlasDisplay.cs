using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.VFX
{
    public sealed class WorldAtlasDisplay : MonoBehaviour
    {
        [Serializable]
        public struct Map
        {
            public Texture2D image;
            public Rect world;
        }

        public Map hub, hunt;
        public GameObject window;
        public RectTransform panel, mapFrame, marker;
        public RawImage terrain, fog;
        public TMP_Text title, subtitle, legend, zoomLabel;
        public Button close, zoom;
        public WindowMotion motion;
        public event Action Closed;
        public bool IsOpen => window.activeSelf;
        public bool IsOverview { get; private set; }

        const float CellSize = 2f;
        const float RevealRadius = 5.5f;
        const float MaximumContinuousStep = 12f;
        public const float FaceDiameter = 648f;
        public const float MapDiameter = FaceDiameter - 18f;
        const float TerrainDiagonal = 568f;
        public static readonly Color32 Obscured = new(28, 34, 32, 255);
        Texture2D exploration;
        Color32[] cells;
        int visited;
        bool hunting, hasPosition, dirty;
        Vector2 lastPosition, heading = Vector2.down;

        void Awake()
        {
            close.onClick.AddListener(Close);
            zoom.onClick.AddListener(ToggleOverview);
        }
        void OnDestroy() => ReleaseFog();

        public void SelectMap(bool isHunt)
        {
            hunting = isHunt;
            var map = hunting ? hunt : hub;
            terrain.texture = map.image;
            fog.gameObject.SetActive(hunting);
            marker.gameObject.SetActive(false);
            hasPosition = false;
            heading = Vector2.down;
            title.text = hunting ? "BẢN ĐỒ KHU SĂN" : "BẢN ĐỒ LÀNG";
            legend.transform.parent.gameObject.SetActive(hunting);
            SetOverview(false);
            if (hunting) EnsureFog();
        }

        void ToggleOverview() => SetOverview(!IsOverview);

        public void SetOverview(bool overview)
        {
            IsOverview = overview;
            zoomLabel.text = overview ? "Zoom gần" : "Toàn cảnh";
            subtitle.text = hunting ? "Địa hình đã đi qua" :
                overview ? "Toàn cảnh làng và vùng ven" : "Khu vực quanh bạn";
            UpdateProjection();
        }

        void UpdateProjection()
        {
            Rect bounds = hunting ? hunt.world : hub.world;
            float visibleDiameter = Mathf.Min(bounds.width, bounds.height) * (hunting ? .88f : .94f);
            float scale = IsOverview ? TerrainDiagonal / bounds.size.magnitude : MapDiameter / visibleDiameter;
            Vector2 player = Rect.NormalizedToPoint(bounds, Rect.PointToNormalized(bounds, lastPosition));
            Vector2 center = bounds.center;
            if (!IsOverview && hasPosition)
            {
                var halfView = Vector2.one * (visibleDiameter * .5f);
                center = Vector2.Max(bounds.min + halfView, Vector2.Min(bounds.max - halfView, player));
                float markerRadius = (MapDiameter * .5f - 18f) / scale;
                center = player - Vector2.ClampMagnitude(player - center, markerRadius);
            }

            Vector2 size = bounds.size * scale;
            mapFrame.sizeDelta = size;
            mapFrame.anchoredPosition = (bounds.center - center) * scale;
            terrain.rectTransform.sizeDelta = size;
            marker.anchoredPosition = (player - center) * scale;
        }

        public void Open()
        {
            if (window.activeSelf) return;
            window.SetActive(true);
            FlushFog();
            motion.Show();
        }

        public void Close()
        {
            if (!window.activeSelf) return;
            motion.Hide(() =>
            {
                window.SetActive(false);
                motion.ResetView();
                Closed?.Invoke();
            });
        }

        public void ResetExploration()
        {
            ReleaseFog();
            hasPosition = false;
            marker.gameObject.SetActive(false);
            if (hunting) EnsureFog();
        }

        public void Track(Vector2 position, Vector2 direction)
        {
            if (!float.IsFinite(position.x) || !float.IsFinite(position.y)) return;
            if (float.IsFinite(direction.x) && float.IsFinite(direction.y) && direction.sqrMagnitude > .001f)
                heading = direction;
            marker.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(-heading.x, heading.y) * Mathf.Rad2Deg);

            if (hunting && (!hasPosition || position != lastPosition))
            {
                EnsureFog();
                float distance = Vector2.Distance(lastPosition, position);
                if (hasPosition && distance <= MaximumContinuousStep)
                {
                    int steps = Mathf.Max(1, Mathf.CeilToInt(distance / CellSize));
                    for (int i = 1; i <= steps; i++) Reveal(Vector2.Lerp(lastPosition, position, i / (float)steps));
                }
                else Reveal(position);
            }
            hasPosition = true;
            lastPosition = position;
            UpdateProjection();
            marker.gameObject.SetActive(true);
        }

        void LateUpdate()
        {
            if (window.activeSelf) FlushFog();
        }

        public void FlushFog()
        {
            if (!hunting || !dirty) return;
            exploration.SetPixels32(cells);
            exploration.Apply(false);
            dirty = false;
        }

        void EnsureFog()
        {
            if (exploration) return;
            int width = Mathf.CeilToInt(hunt.world.width / CellSize);
            int height = Mathf.CeilToInt(hunt.world.height / CellSize);
            exploration = new Texture2D(width, height, TextureFormat.RGBA32, false)
            {
                name = "Hunt exploration",
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };
            cells = new Color32[width * height];
            Array.Fill(cells, Obscured);
            visited = 0;
            fog.texture = exploration;
            dirty = true;
            FlushFog();
        }

        void Reveal(Vector2 position)
        {
            Rect bounds = hunt.world;
            int width = exploration.width, height = exploration.height;
            var cell = new Vector2(bounds.width / width, bounds.height / height);
            Vector2 p = position - bounds.min;
            int xMin = Mathf.Max(0, Mathf.FloorToInt((p.x - RevealRadius) / cell.x));
            int xMax = Mathf.Min(width - 1, Mathf.FloorToInt((p.x + RevealRadius) / cell.x));
            int yMin = Mathf.Max(0, Mathf.FloorToInt((p.y - RevealRadius) / cell.y));
            int yMax = Mathf.Min(height - 1, Mathf.FloorToInt((p.y + RevealRadius) / cell.y));
            for (int y = yMin; y <= yMax; y++)
            for (int x = xMin; x <= xMax; x++)
            {
                int index = y * width + x;
                var center = new Vector2((x + .5f) * cell.x, (y + .5f) * cell.y);
                if (cells[index].a == 0 || (center - p).sqrMagnitude > RevealRadius * RevealRadius) continue;
                cells[index] = default;
                visited++;
                dirty = true;
            }
        }

        public int RevealedCells => visited;

        void ReleaseFog()
        {
            if (exploration)
            {
                if (Application.isPlaying) Destroy(exploration);
                else DestroyImmediate(exploration);
            }
            exploration = null;
            cells = null;
            visited = 0;
            dirty = false;
        }
    }
}
