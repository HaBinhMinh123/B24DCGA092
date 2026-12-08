using MineDemo.Interaction;
using MineDemo.Player;
using MineDemo.UI;
using UnityEngine;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class ScenePortal : MonoBehaviour, IInteractable
    {
        public enum Destination { Shop, Hub, Mine, Hunt, Restaurant, Home }
        public enum EntryMode { Interact, WalkIn, ConfirmWalkIn }
        [SerializeField] private SceneFlowDefinition sceneFlow;
        [SerializeField] private Destination destination;
        public Destination Target => destination;
        [SerializeField] private EntryMode entryMode;
        [SerializeField] private PlayerInputController walkingPlayer;
        [SerializeField] private MineEntryConfirmation confirmation;
        [SerializeField, Min(.05f)] private float thresholdDepth = .4f;
        [SerializeField, Min(.05f)] private float thresholdHalfWidth = .45f;
        private PlayerMovement movement;
        private bool requiresExit = true, awaitingConfirmation;
        private GameObject pendingActor;
        private PlayerInputController lockedInput;
        public EntryMode Mode => entryMode;
        [SerializeField] private HubEntryMode hubEntry = HubEntryMode.FromShop;
        [SerializeField] private string interactionLabel = "Open Shop";
        private bool loading;
        [SerializeField, Min(0)] private float approachRadius;
        [SerializeField] private Vector2 approachDirection = Vector2.down;
        public bool CanTarget(GameObject actor) => entryMode == EntryMode.Interact && CanApproach(actor);
        public bool CanApproach(GameObject actor)
        {
            if (actor == null) return false;
            if (approachRadius <= 0) return true;
            Vector2 delta = actor.transform.position - transform.position;
            return delta.sqrMagnitude <= approachRadius * approachRadius && Vector2.Dot(delta, approachDirection.normalized) >= -.12f;
        }
        public string InteractionPrompt => entryMode != EntryMode.Interact ? null : IsClosed ? (destination == Destination.Shop ? "Cửa hàng tạm đóng" : "Hầm mỏ tạm đóng") : "[F] " + interactionLabel;
        public bool IsClosed => destination == Destination.Mine || destination == Destination.Shop;
        private string ClosedText => destination == Destination.Shop ? "CỬA HÀNG TẠM ĐÓNG" : "HẦM MỎ TẠM ĐÓNG";
        private void Awake() { if (walkingPlayer != null) movement=walkingPlayer.GetComponent<PlayerMovement>(); }
        private void Start()
        {
            if (!IsClosed) return;
            var label = new GameObject("Closed Sign").AddComponent<TMPro.TextMeshPro>();
            label.transform.SetParent(transform, false);
            var s = transform.lossyScale;
            label.transform.localScale = new Vector3(1 / Mathf.Max(.01f, Mathf.Abs(s.x)), 1 / Mathf.Max(.01f, Mathf.Abs(s.y)), 1);
            label.transform.position = transform.position + Vector3.up * 1.6f;
            foreach (var text in FindObjectsByType<TMPro.TMP_Text>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (text != label && text.font != null) { label.font = text.font; break; }
            label.text = ClosedText; label.fontSize = 6; label.fontStyle = TMPro.FontStyles.Bold; label.alignment = TMPro.TextAlignmentOptions.Center;
            label.color = new Color(1, .86f, .62f); label.rectTransform.sizeDelta = new Vector2(8, 2); label.sortingOrder = 29500;
        }
        private void Update()
        {
            if (entryMode == EntryMode.Interact || walkingPlayer == null || movement == null || IsClosed) return;
            Vector2 delta=walkingPlayer.transform.position-transform.position;
            Vector2 front=approachDirection.sqrMagnitude>.001f ? approachDirection.normalized : Vector2.down;
            float depth=Vector2.Dot(delta,front), lateral=Mathf.Abs(Vector2.Dot(delta,new Vector2(-front.y,front.x)));
            if (depth>Mathf.Max(.8f,thresholdDepth+.3f) || lateral>thresholdHalfWidth+.3f || depth<-.2f) requiresExit=false;
            if (requiresExit || awaitingConfirmation || loading || SceneTransition.IsLoading || walkingPlayer.GameplayBlocked ||
                !movement.IsGrounded || movement.VisualHeight>.05f || depth<-.05f || depth>thresholdDepth || lateral>thresholdHalfWidth ||
                Vector2.Dot(movement.MovementInput,-front)<.2f || !CanApproach(walkingPlayer.gameObject)) return;
            requiresExit=true;
            if (entryMode == EntryMode.WalkIn) BeginLoad(walkingPlayer.gameObject);
            else
            {
                pendingActor=walkingPlayer.gameObject; awaitingConfirmation=true;
                if (confirmation == null || !confirmation.TryShow(this,pendingActor)) CancelPending();
            }
        }
        public bool CanConfirmEntry(GameObject actor) => awaitingConfirmation && pendingActor == actor && !loading &&
            !SceneTransition.IsLoading && CanApproach(actor);
        public void CancelPending() { awaitingConfirmation=false; pendingActor=null; }
        public bool ConfirmEntry(GameObject actor)
        {
            if (!CanConfirmEntry(actor)) { CancelPending(); return false; }
            CancelPending(); return BeginLoad(actor);
        }
        public void Interact(GameObject interactor)
        {
            if (loading || sceneFlow == null || interactor == null || !CanTarget(interactor)) return;
            var input = interactor.GetComponent<PlayerInputController>();
            var interaction = interactor.GetComponent<PlayerInteraction>();
            if (input == null || input.GameplayBlocked || interaction == null ||
                !ReferenceEquals(interaction.GetCurrentTarget(), this)) return;
            BeginLoad(interactor);
        }
        public static System.Func<System.Action, bool> BeforeLeavingToHub;
        public static System.Func<Destination, bool> TutorialGate;

        private bool BeginLoad(GameObject actor)
        {
            if (loading || sceneFlow == null || actor == null || IsClosed || SceneTransition.IsLoading || !CanApproach(actor)) return false;
            var input=actor.GetComponent<PlayerInputController>();
            if (input == null || input.GameplayBlocked) return false;
            if (TutorialGate != null && !TutorialGate(destination)) return false;
            if (destination == Destination.Hub && BeforeLeavingToHub != null && BeforeLeavingToHub(() => { if (this != null) BeginLoad(actor); })) return true;
            loading=true;
            if (SceneTransitionCurtain.Instance == null) { lockedInput=input; input.SetGameplayBlocked(this,true); }
            void Completed(bool success) { if (this != null && !success) ResetLoad(); }
            bool accepted=destination == Destination.Hunt ? SceneTransition.TryLoad(sceneFlow.HuntScene,Completed) :
                destination == Destination.Restaurant ? SceneTransition.TryLoad(sceneFlow.RestaurantScene,Completed) :
                destination == Destination.Home ? SceneTransition.TryLoad(sceneFlow.HomeScene,Completed) : SceneTransition.TryEnterHub(sceneFlow,hubEntry,Completed);
            if (!accepted) ResetLoad();
            return accepted;
        }
        private void ResetLoad()
        {
            loading=false;
            if (lockedInput != null) lockedInput.SetGameplayBlocked(this,false);
            lockedInput=null;
        }
        private void OnDisable() { CancelPending(); ResetLoad(); }
    }
}
