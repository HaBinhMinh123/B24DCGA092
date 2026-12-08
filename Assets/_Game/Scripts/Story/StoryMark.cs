using MineDemo.Hunting;
using MineDemo.Interaction;
using MineDemo.Player;
using MineDemo.Progression;
using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class StoryMark : MonoBehaviour, IInteractable
    {
        public enum Kind { RouteMark, Cookbook, Rubbing }
        public Kind kind;
        SpriteRenderer glint;
        Collider2D trigger;

        public static StoryMark Make(Kind kind, Vector2 at, Transform parent, SpriteRenderer lookLike)
        {
            var go = new GameObject(kind == Kind.RouteMark ? "Story Route Mark" : kind == Kind.Cookbook ? "Story Old Cookbook" : "Story Ruin Rubbing") { layer = LayerMask.NameToLayer("Interactable") };
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var c = go.AddComponent<CircleCollider2D>(); c.isTrigger = true; c.radius = 1.1f;
            var mark = go.AddComponent<StoryMark>();
            mark.kind = kind; mark.trigger = c;
            var icon = new GameObject("Glint").AddComponent<SpriteRenderer>();
            icon.transform.SetParent(go.transform, false);
            icon.sprite = StoryItems.Icon(kind == Kind.RouteMark ? StoryItems.StreamNotes : kind == Kind.Cookbook ? StoryItems.OldCookbook : StoryItems.RuinRubbing);
            if (icon.sprite != null) icon.transform.localScale = Vector3.one * (.55f / Mathf.Max(.01f, icon.sprite.bounds.size.y));
            if (lookLike != null) { icon.sortingLayerID = lookLike.sortingLayerID; icon.sharedMaterial = lookLike.sharedMaterial; }
            icon.sortingOrder = HuntingVfx.OrderAt(at, 6);
            mark.glint = icon;
            mark.Refresh();
            return mark;
        }

        static GameSession Game => GameSession.Instance;
        public bool Available => Game != null && (kind == Kind.RouteMark
            ? Game.StoryMilestone == 7 && !Game.HasStoryFlag(ChapterOne.M7Mark)
            : kind == Kind.Cookbook ? Game.StoryMilestone == 8 && !Game.HasStoryFlag(ChapterOne.M8Cookbook)
            : Game.StoryMilestone == 10 && !Game.HasStoryFlag(ChapterOne.M10Rubbing));
        public bool Guarded => kind == Kind.Cookbook && Game != null && !Game.HasStoryFlag(ChapterOne.M8Guard);
        public bool GlintShown => glint != null && glint.enabled;

        public string InteractionPrompt => !Available ? null
            : kind == Kind.RouteMark ? "[F] Xem dấu khắc dưới gốc cây"
            : kind == Kind.Rubbing ? "[F] Chà lại dấu khắc trên vách phế tích"
            : Guarded ? "Con xương canh cửa còn đứng gác" : "[F] Nhặt cuốn sổ cũ";

        public void Interact(GameObject interactor)
        {
            if (!Available || Guarded || interactor == null) return;
            var input = interactor.GetComponent<PlayerInputController>();
            if (input != null && input.GameplayBlocked) return;
            bool done = kind == Kind.RouteMark ? ChapterOne.MarkRecorded() : kind == Kind.Cookbook ? ChapterOne.CookbookTaken() : ChapterOne.RubbingTaken();
            if (done) HuntingVfx.Play(v => v.lootPickup, transform.position, HuntingVfx.OrderAt(transform.position, 5));
            Refresh();
        }

        void Update()
        {
            Refresh();
            if (glint != null && glint.enabled) glint.transform.localPosition = new Vector3(0, .4f + Mathf.Sin(Time.time * 2.4f) * .08f, 0);
        }

        void Refresh()
        {
            bool on = Available;
            if (glint != null && glint.enabled != on) glint.enabled = on;
            if (trigger != null && trigger.enabled != on) trigger.enabled = on;
        }
    }
}
