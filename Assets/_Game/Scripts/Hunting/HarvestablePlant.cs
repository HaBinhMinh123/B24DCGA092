using MineDemo.Interaction;
using MineDemo.Mining;
using MineDemo.Player;
using MineDemo.Progression;
using MineDemo.VFX;
using UnityEngine;
using UnityEngine.InputSystem;

namespace MineDemo.Hunting
{
    [DisallowMultipleComponent]
    public sealed class HarvestablePlant : MonoBehaviour, IInteractable
    {
        [SerializeField] private ResourceDefinition resource;
        [SerializeField, Min(1)] private int amount = 2;
        [SerializeField, Min(.1f)] private float harvestSeconds = 1.5f;
        [SerializeField, Min(1)] private float regrowSeconds = 300;
        [SerializeField] private string verb = "Hái";
        [SerializeField] private BerryPlantVisual visual;
        [Header("Bar above the plant (world space)")]
        [SerializeField] private Sprite barSprite;
        [SerializeField] private Material barMaterial;
        [SerializeField] private float barHeight = 1.2f;
        [SerializeField, Min(.1f)] private float barWidth = .9f;
        private PlayerInputController lockedInput;
        private Transform bar, fill;
        private float progress, regrowAt;
        private int startedFrame, cancelledFrame = -10;

        public ResourceDefinition Resource => resource;
        public int Amount => amount;
        public float HarvestSeconds => harvestSeconds;
        public static HarvestablePlant Current { get; private set; }
        public bool Ready { get; private set; } = true;
        public bool Harvesting { get; private set; }
        public float Progress => Harvesting ? Mathf.Clamp01(progress / harvestSeconds) : 0;
        private static bool HudBar => MineDemo.UI.FeedbackUILibrary.Instance != null && MineDemo.UI.FeedbackUILibrary.Instance.harvestProgress != null;
        public bool BarVisible => HudBar ? Harvesting && MineDemo.UI.ScreenFeedback.ProgressVisible : bar != null && bar.gameObject.activeSelf;
        public string InteractionPrompt => Ready && !Harvesting && resource != null ? "[F] " + verb + " " + resource.DisplayName.ToLowerInvariant() : null;

        public void Interact(GameObject interactor)
        {
            if (!Ready || Harvesting || resource == null || interactor == null || Time.frameCount <= cancelledFrame + 1) return;
            var input = interactor.GetComponent<PlayerInputController>();
            if (input == null || input.GameplayBlocked) return;
            if (!PlayerStamina.TrySpend(PlayerStamina.Action.Harvest)) return;
            lockedInput = input; input.SetGameplayBlocked(this, true);
            Harvesting = true; progress = 0; startedFrame = Time.frameCount; Current = this;
            ShowBar();
        }

        private void Update()
        {
            if (!Ready && Time.time >= regrowAt) Regrow();
            if (!Harvesting) return;
            var keys = Keyboard.current;
            if (keys != null && Time.frameCount > startedFrame && (keys.fKey.wasPressedThisFrame || keys.escapeKey.wasPressedThisFrame)) { Cancel(); return; }
            progress += Time.deltaTime;
            ShowBar();
            if (progress >= harvestSeconds) Complete();
        }

        public bool Cancel()
        {
            if (!Harvesting) return false;
            cancelledFrame = Time.frameCount;
            Finish();
            return true;
        }

        private void Complete()
        {
            CharacterLevel.Award(resource != null ? resource.GatherXp : CharacterLevel.XpHarvest);
            HuntingVfx.Play(v => v.gatherLeaves, transform.position + Vector3.up * .3f, HuntingVfx.OrderAt(transform.position, 5));
            int added = GameSession.EnsureInstance().Inventory.Add(resource, amount), dropped = amount - added;
            MineDemo.UI.ScreenFeedback.ItemReceived(resource, added);
            if (dropped > 0)
            {
                var drop = new GameObject(resource.DisplayName + " Resource");
                drop.transform.position = transform.position + Vector3.down * .4f;
                drop.transform.localScale = Vector3.one * (.5f / Mathf.Max(.01f, Mathf.Max(resource.Sprite.bounds.size.x, resource.Sprite.bounds.size.y)));
                drop.AddComponent<ResourcePickup>().Initialize(resource, dropped);
            }
            Ready = false; regrowAt = Time.time + regrowSeconds;
            if (visual != null) visual.SetHarvested(true);
            LastAdded = added;
            Finish();
        }
        public int LastAdded { get; private set; }

        public void Regrow()
        {
            Ready = true;
            if (visual != null) visual.SetHarvested(false);
        }

        private void Finish()
        {
            Harvesting = false;
            if (Current == this) Current = null;
            if (bar != null) bar.gameObject.SetActive(false);
            if (HudBar) MineDemo.UI.ScreenFeedback.HideProgress();
            if (lockedInput != null) lockedInput.SetGameplayBlocked(this, false);
            lockedInput = null;
        }

        private void ShowBar()
        {
            if (HudBar)
            {
                var at = lockedInput != null ? MineDemo.UI.ScreenFeedback.Head(lockedInput.transform) : transform.position;
                string label = "Đang " + verb.ToLowerInvariant() + " " + (resource != null ? resource.DisplayName.ToLowerInvariant() : "") + "…";
                if (!MineDemo.UI.ScreenFeedback.ProgressVisible || MineDemo.UI.ScreenFeedback.ProgressLabel != label) MineDemo.UI.ScreenFeedback.ShowProgress(label, at);
                MineDemo.UI.ScreenFeedback.SetProgress(Progress, at);
                return;
            }
            if (barSprite == null) return;
            if (bar == null)
            {
                bar = new GameObject("Harvest Bar").transform; bar.SetParent(transform, false); bar.localPosition = new Vector3(0, barHeight, 0);
                Part("Frame", new Color(.16f, .11f, .08f), -barWidth / 2 - .05f, barWidth + .1f, .2f, 30000);
                Part("Track", new Color(.32f, .24f, .17f), -barWidth / 2, barWidth, .1f, 30001);
                fill = Part("Fill", new Color(.62f, .86f, .36f), -barWidth / 2, 0, .1f, 30002);
            }
            bar.gameObject.SetActive(Harvesting);
            fill.localScale = new Vector3(barWidth * Progress, fill.localScale.y, 1);
        }

        private Transform Part(string name, Color color, float x, float width, float height, int order)
        {
            var sr = new GameObject(name).AddComponent<SpriteRenderer>();
            sr.transform.SetParent(bar, false); sr.transform.localPosition = new Vector3(x, 0, 0); sr.transform.localScale = new Vector3(width, height, 1);
            sr.sprite = barSprite; sr.color = color; sr.sortingOrder = order;
            if (barMaterial != null) sr.sharedMaterial = barMaterial;
            return sr.transform;
        }

        private void OnDisable() { if (Harvesting) Finish(); }
    }
}
