using UnityEngine;

namespace MineDemo.World
{
    public enum HubEntryMode { Default, FromMine, FromShop, FromHunt, FromRestaurant, FromHome }

    [CreateAssetMenu(menuName = "Mine Demo/Scene Flow")]
    public sealed class SceneFlowDefinition : ScriptableObject
    {
        [SerializeField] private string mainMenuScene;
        [SerializeField] private string hubScene;
        [SerializeField] private string huntScene;
        [SerializeField] private string restaurantScene;
        [SerializeField] private string homeScene;
        public string MainMenuScene => mainMenuScene;
        public string HubScene => hubScene;
        public string HuntScene => huntScene;
        public string RestaurantScene => restaurantScene;
        public string HomeScene => homeScene;
    }
}
