using UnityEngine;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class HuntingVfx : MonoBehaviour
    {
        public GameObject arrow, bowRelease, swordSlash, knifeSlash, animalHit, boneBreak, deathPuff, magicCast, gatherLeaves, lootPickup, footDust;
        [Tooltip("Unlit sprite material for the effects (full brightness day and night); empty = the prefab's own.")]
        public Material unlit;
        [Tooltip("Scale for the effects (whole numbers keep the pixel art crisp).")]
        [Min(.5f)] public float scale = 2;

        public static HuntingVfx Instance { get; private set; }
        public static int Played { get; private set; }
        public static string LastPlayed { get; private set; }
        public static Vector2 LastAt { get; private set; }

        private void OnEnable() => Instance = this;
        private void OnDisable() { if (Instance == this) Instance = null; }

        public static int OrderAt(Vector2 feet, int offset = 1) => 1000 - Mathf.RoundToInt(feet.y * 100f) + offset;

        public static GameObject Play(System.Func<HuntingVfx, GameObject> pick, Vector2 at, int order, float angle = 0, float size = 1)
        {
            var library = Instance;
            var prefab = library != null ? pick(library) : null;
            if (prefab == null) return null;
            var go = Instantiate(prefab, new Vector3(at.x, at.y, 0), Quaternion.Euler(0, 0, angle));
            go.transform.localScale = prefab.transform.localScale * library.scale * size * library.Base(prefab);
            foreach (var sr in go.GetComponentsInChildren<SpriteRenderer>(true))
            {
                sr.sortingOrder = order;
                if (library.unlit != null) sr.sharedMaterial = library.unlit;
            }
            Destroy(go, 2f);
            Played++; LastPlayed = prefab.name; LastAt = at;
            return go;
        }

        private float Base(GameObject prefab) =>
            prefab == animalHit || prefab == lootPickup || prefab == gatherLeaves ? .75f : prefab == arrow ? 1f / Mathf.Max(.01f, scale) : .5f;

        public static void Slash(bool sword, Vector2 at, Vector2 direction, Vector2 feet) =>
            Play(v => sword ? v.swordSlash : v.knifeSlash, at, Mathf.Max(OrderAt(feet, 8), OrderAt(at, 8)), 180 + Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }
}
