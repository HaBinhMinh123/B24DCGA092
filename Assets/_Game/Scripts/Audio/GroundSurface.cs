using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;

namespace MineDemo.Audio
{
    public static class GroundSurface
    {
        static readonly List<Tilemap> maps = new List<Tilemap>();
        static int sceneHandle = -1;
        static float refreshedAt;

        public static int At(Vector3 position)
        {
            var scene = SceneManager.GetActiveScene();
            if (scene.handle != sceneHandle || Time.unscaledTime - refreshedAt > 10) Refresh(scene);
            var library = GameAudio.Library;
            if (library != null)
                foreach (var map in maps)
                {
                    if (map == null || !map.isActiveAndEnabled) continue;
                    var tile = map.GetTile(map.WorldToCell(position));
                    if (tile != null && library.TrySurface(tile, out int surface)) return surface;
                }
            return SceneFloor(scene.name);
        }

        public static int SceneFloor(string scene) =>
            scene == "RestaurantScene" || scene == "HomeScene" || scene == "ShopScene" ? GameAudio.Wood :
            scene == "MineScene" ? GameAudio.Stone : GameAudio.Grass;

        static void Refresh(Scene scene)
        {
            sceneHandle = scene.handle; refreshedAt = Time.unscaledTime;
            maps.Clear();
            maps.AddRange(Object.FindObjectsByType<Tilemap>(FindObjectsSortMode.None));
            int Key(Tilemap m) => m.TryGetComponent<TilemapRenderer>(out var r) ? SortingLayer.GetLayerValueFromID(r.sortingLayerID) * 100000 + r.sortingOrder : int.MinValue;
            maps.Sort((a, b) => Key(b).CompareTo(Key(a)));
        }
    }
}
