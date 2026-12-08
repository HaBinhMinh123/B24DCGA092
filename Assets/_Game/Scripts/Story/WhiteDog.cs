using System.Collections;
using System.Linq;
using MineDemo.Interaction;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.VFX;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class WhiteDog : MonoBehaviour, IInteractable
    {
        public enum Mode { Wounded, Following, Resting }
        public Mode Current { get; private set; }
        public static WhiteDog Instance { get; private set; }
        public bool Healing { get; private set; }
        public WhiteDogRescueVisualDisplay Look { get; private set; }
        public float Gap => player != null ? Vector2.Distance(player.position, transform.position) : float.MaxValue;

        Transform player;
        SpriteRenderer[] parts;
        Collider2D trigger;
        GameObject pair;
        Renderer[] hidden;
        PlayerInputController blocked;
        bool faceLeft = true;

        static GameSession Game => GameSession.Instance;

        public static WhiteDog Make(Mode mode, Vector2 at, Transform parent = null)
        {
            var prefab = MineDemo.UI.FeedbackUILibrary.Instance != null ? MineDemo.UI.FeedbackUILibrary.Instance.whiteDog : null;
            if (prefab == null) return null;
            var go = new GameObject("White Dog") { layer = LayerMask.NameToLayer("Interactable") };
            if (parent != null) go.transform.SetParent(parent, false);
            go.transform.position = at;
            var c = go.AddComponent<CircleCollider2D>(); c.isTrigger = true; c.radius = 1f;
            var dog = go.AddComponent<WhiteDog>();
            dog.trigger = c;
            var visual = Instantiate(prefab, go.transform, false);
            visual.name = "Visual";
            dog.Look = visual.GetComponent<WhiteDogRescueVisualDisplay>();
            dog.parts = visual.GetComponentsInChildren<SpriteRenderer>(true);
            var move = FindAnyObjectByType<PlayerMovement>();
            dog.player = move != null ? move.transform : null;
            var body = move != null ? move.GetComponentsInChildren<SpriteRenderer>().OrderByDescending(r => r.bounds.size.y).FirstOrDefault() : null;
            if (body != null) foreach (var sr in dog.parts) { sr.sortingLayerID = body.sortingLayerID; sr.sharedMaterial = body.sharedMaterial; }
            dog.Set(mode);
            return dog;
        }

        void Awake() => Instance = this;
        void OnDestroy()
        {
            if (Instance == this) Instance = null;
            Restore();
        }

        void Set(Mode mode)
        {
            Current = mode;
            if (trigger != null) trigger.enabled = mode == Mode.Wounded;
            if (Look == null) return;
            if (mode == Mode.Wounded) Look.SetPose(WhiteDogRescueVisualDisplay.Pose.Wounded, true, true);
            else Look.SetPose(WhiteDogRescueVisualDisplay.Pose.Idle, mode == Mode.Resting ? false : faceLeft, true);
        }

        public bool CanHeal => Current == Mode.Wounded && !Healing && Game != null && Game.HasStoryFlag(ChapterOne.DogWolves) && !Game.HasStoryFlag(ChapterOne.DogHealed);
        public string InteractionPrompt => Current != Mode.Wounded || Healing ? null : CanHeal ? "[F] Băng chân cho chó" : "Hạ hai con sói trước đã";

        public void Interact(GameObject interactor)
        {
            if (!CanHeal || interactor == null) return;
            var input = interactor.GetComponent<PlayerInputController>();
            if (input != null && input.GameplayBlocked) return;
            StartCoroutine(Heal(interactor, input));
        }

        IEnumerator Heal(GameObject who, PlayerInputController input)
        {
            Healing = true;
            if (trigger != null) trigger.enabled = false;
            blocked = input;
            if (input != null) input.SetGameplayBlocked(this, true);
            ChapterOneForest.Tell("Ngoan nào, để tao băng chân cho. Rồi mình về nhà.");
            var prefab = MineDemo.UI.FeedbackUILibrary.Instance != null ? MineDemo.UI.FeedbackUILibrary.Instance.healWhiteDog : null;
            bool ended = false;
            if (prefab != null)
            {
                hidden = who.GetComponentsInChildren<Renderer>().Where(r => !r.forceRenderingOff).Concat(parts ?? new SpriteRenderer[0]).ToArray();
                foreach (var r in hidden) r.forceRenderingOff = true;
                var feet = prefab.transform.Find("Dog_Feet");
                Vector2 offset = feet != null ? (Vector2)feet.localPosition : new Vector2(.35f, 0);
                pair = Instantiate(prefab, (Vector2)transform.position - offset, Quaternion.identity);
                pair.name = "Heal White Dog";
                foreach (var sr in pair.GetComponentsInChildren<SpriteRenderer>(true))
                {
                    if (parts != null && parts.Length > 0) { sr.sortingLayerID = parts[0].sortingLayerID; sr.sharedMaterial = parts[0].sharedMaterial; }
                    sr.sortingOrder = Order(transform.position);
                }
                var events = pair.GetComponentInChildren<HunterAnimationEvents>(true);
                if (events != null) events.ActionEnd += () => ended = true;
                for (float t = 0; !ended && t < 4f; t += Time.deltaTime) yield return null;
            }
            Restore();
            ChapterOne.DogBandaged();
            if (Look != null)
            {
                faceLeft = player == null || player.position.x < transform.position.x;
                bool up = false;
                Look.Recovered += () => up = true;
                Look.SetPose(WhiteDogRescueVisualDisplay.Pose.Recover, faceLeft, true);
                for (float t = 0; !up && t < 2f; t += Time.deltaTime) yield return null;
            }
            if (blocked != null) { blocked.SetGameplayBlocked(this, false); blocked = null; }
            Healing = false;
            Set(Mode.Following);
            ChapterOneForest.Tell("Chó trắng đi theo cháu · đưa nó về nhà");
        }

        void Restore()
        {
            if (pair != null) { Destroy(pair); pair = null; }
            if (hidden != null) { foreach (var r in hidden) if (r != null) r.forceRenderingOff = false; hidden = null; }
            if (blocked != null) { blocked.SetGameplayBlocked(this, false); blocked = null; }
        }

        static int Order(Vector2 feet) => 1000 - Mathf.RoundToInt(feet.y * 100f);

        void Update()
        {
            if (player == null) { var move = FindAnyObjectByType<PlayerMovement>(); if (move != null) player = move.transform; }
            if (Current == Mode.Following && !Healing) Follow();
            if (parts != null) { int order = Order(transform.position); foreach (var sr in parts) if (sr != null) sr.sortingOrder = order; }
        }

        void Follow()
        {
            if (player == null || Look == null) return;
            Vector2 p = player.position, at = transform.position, to = p - at;
            float d = to.magnitude;
            if (d > 10f) { transform.position = p + new Vector2(faceLeft ? 1.1f : -1.1f, -.2f); return; }
            if (d > 1.25f)
            {
                var move = player.GetComponent<PlayerMovement>();
                float speed = (move != null ? move.CurrentSpeed : 3f) * (d > 2.6f ? 1.15f : .85f);
                transform.position = Vector2.MoveTowards(at, p - to.normalized * 1.1f, speed * Time.deltaTime);
                if (Mathf.Abs(to.x) > .05f) faceLeft = to.x < 0;
                Look.SetPose(WhiteDogRescueVisualDisplay.Pose.Walk, faceLeft);
            }
            else Look.SetPose(WhiteDogRescueVisualDisplay.Pose.Idle, faceLeft);
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Hook()
        {
            SceneManager.sceneLoaded -= Loaded; SceneManager.sceneLoaded += Loaded;
            Loaded(SceneManager.GetActiveScene(), LoadSceneMode.Single);
        }

        static void Loaded(Scene scene, LoadSceneMode mode)
        {
            var g = Game;
            if (g == null || !g.HasStoryFlag(ChapterOne.DogHealed) || Instance != null && Instance.gameObject.scene == scene) return;
            if (scene.name == "HomeScene") Spawn(scene, Mode.Resting);
            else if ((scene.name == "HubScene" || scene.name == "HuntScene") && !g.HasStoryFlag(ChapterOne.DogHome)) Spawn(scene, Mode.Following);
        }

        static void Spawn(Scene scene, Mode mode)
        {
            var dog = Make(mode, new Vector2(0, -1000));
            if (dog == null) return;
            SceneManager.MoveGameObjectToScene(dog.gameObject, scene);
            dog.placeOnStart = true;
        }

        bool placeOnStart;
        void Start()
        {
            if (!placeOnStart) return;
            if (Current == Mode.Resting)
            {
                var kitchen = FindAnyObjectByType<HomeKitchen>();
                var col = kitchen != null ? kitchen.GetComponent<Collider2D>() : null;
                Vector2 stove = col != null ? (Vector2)col.bounds.center : kitchen != null ? (Vector2)kitchen.transform.position : Vector2.zero;
                float below = col != null ? col.bounds.min.y : stove.y;
                transform.position = new Vector2(stove.x - 1.5f, below + .15f);
                ChapterOne.DogCameHome();
            }
            else if (player != null) transform.position = (Vector2)player.position + new Vector2(1.1f, -.2f);
        }
    }
}
