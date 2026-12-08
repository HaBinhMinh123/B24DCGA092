using MineDemo.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MineDemo.UI
{
    public sealed class DialogueUI : ShopPanelUI
    {
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text lineText;
        [SerializeField] private Button continueButton;
        [SerializeField] private TMP_Text continueLabel;
        private DialogueDefinition dialogue;
        private string speaker;
        private int index;
        protected override void OnEnable()
        {
            base.OnEnable();
            if (!isActiveAndEnabled) return;
            if (speakerText == null || lineText == null || continueButton == null)
            { Debug.LogError("Assign dialogue speaker, line and Continue button.", this); enabled = false; return; }
            continueButton.onClick.AddListener(Advance);
        }
        private Image portrait;
        private Sprite defaultPortrait;
        private bool speakerPortrait;
        public bool UsesStyledWindow { get; private set; }
        public Sprite Portrait => portrait != null ? portrait.sprite : null;
        protected override void Awake()
        {
            var prefab = FeedbackUILibrary.Instance != null ? FeedbackUILibrary.Instance.dialogue : null;
            if (prefab != null && panel != null)
            {
                var view = Instantiate(prefab, panel.transform.parent, false);
                view.name = "Woodland Dialogue";
                var rt = (RectTransform)view.transform;
                rt.anchorMin = rt.anchorMax = new Vector2(.5f, 0); rt.pivot = new Vector2(.5f, .5f); rt.anchoredPosition = new Vector2(0, 150);
                T Child<T>(string name) where T : Component { foreach (var t in view.GetComponentsInChildren<T>(true)) if (t.name == name) return t; return null; }
                var speakerView = Child<TMP_Text>("Speaker"); var lineView = Child<TMP_Text>("Line"); var next = Child<Button>("Continue"); var close = Child<Button>("Close");
                if (speakerView != null && lineView != null && next != null && close != null)
                {
                    panel.SetActive(false); panel = view;
                    speakerText = speakerView; lineText = lineView; continueButton = next; CloseButton = close;
                    foreach (var t in next.GetComponentsInChildren<TMP_Text>(true)) { continueLabel = t; break; }
                    portrait = Child<Image>("Item icon");
                    defaultPortrait = portrait != null ? portrait.sprite : null;
                    UsesStyledWindow = true;
                }
                else Destroy(view);
            }
            base.Awake();
        }
        public bool TryShow(string speakerName, DialogueDefinition definition, Sprite speakerSprite)
        {
            if (portrait != null) { portrait.sprite = speakerSprite != null ? speakerSprite : defaultPortrait; portrait.enabled = portrait.sprite != null; portrait.preserveAspect = true; }
            speakerPortrait = true;
            try { return TryShow(speakerName, definition); } finally { speakerPortrait = false; }
        }
        public bool TryShow(string speakerName, DialogueDefinition definition)
        {
            if (IsOpen || playerInput == null || playerInput.GameplayBlocked || definition == null || definition.LineCount == 0) return false;
            if (portrait != null && !speakerPortrait) { portrait.sprite = defaultPortrait; portrait.enabled = defaultPortrait != null; }
            speaker = speakerName; dialogue = definition; index = 0;
            bool opened = TryOpen();
            if (opened) Mumble();
            return opened;
        }
        private void Mumble() { if (!string.IsNullOrEmpty(speaker)) MineDemo.Audio.GameAudio.Play("Npc/Talk"); }
        protected override void Refresh()
        {
            if (!IsOpen || dialogue == null) return;
            speakerText.text = speaker;
            lineText.text = dialogue.Lines[index];
            if(continueLabel!=null)continueLabel.text=UsesStyledWindow?(index+1>=dialogue.LineCount?"Kết thúc  ›":"Nghe tiếp  ›"):index+1>=dialogue.LineCount?"KẾT THÚC":"NGHE TIẾP";
        }
        private void Advance()
        {
            if (!IsOpen || dialogue == null) return;
            if (++index >= dialogue.LineCount) { Close(); return; }
            Mumble();
            Refresh();
        }
        protected override void OnDisable()
        {
            if (continueButton != null) continueButton.onClick.RemoveListener(Advance);
            base.OnDisable();
        }
    }
}
