using MineDemo.Progression;
using UnityEngine;

namespace MineDemo.World
{
    [DefaultExecutionOrder(-100), DisallowMultipleComponent]
    public sealed class HubSpawnController : MonoBehaviour
    {
        [SerializeField] private Transform player;
        [SerializeField] private Transform defaultSpawn;
        [SerializeField] private Transform mineReturnSpawn;
        [SerializeField] private Transform shopReturnSpawn;
        [SerializeField] private Transform huntReturnSpawn;
        [SerializeField] private Transform restaurantReturnSpawn;
        [SerializeField] private Transform homeReturnSpawn;
        public HubEntryMode LastEntryMode { get; private set; }

        private void Awake()
        {
            LastEntryMode = GameSession.EnsureInstance().ConsumeHubEntry();
            var spawn = LastEntryMode == HubEntryMode.FromMine ? mineReturnSpawn :
                LastEntryMode == HubEntryMode.FromShop ? shopReturnSpawn :
                LastEntryMode == HubEntryMode.FromHunt && huntReturnSpawn != null ? huntReturnSpawn :
                LastEntryMode == HubEntryMode.FromRestaurant && restaurantReturnSpawn != null ? restaurantReturnSpawn :
                LastEntryMode == HubEntryMode.FromHome && homeReturnSpawn != null ? homeReturnSpawn : defaultSpawn;
            if (player == null || spawn == null)
            { Debug.LogError("Assign Player and all three Hub spawn points.", this); return; }
            player.position = spawn.position;
            var body = player.GetComponent<Rigidbody2D>();
            if (body != null) { body.position = spawn.position; body.linearVelocity = Vector2.zero; }
        }
    }
}
