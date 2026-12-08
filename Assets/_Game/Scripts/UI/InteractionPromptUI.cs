using MineDemo.Player;
using UnityEngine;
using TMPro;
using MineDemo.Mining;

namespace MineDemo.UI
{
    public sealed class InteractionPromptUI : MonoBehaviour
    {
        [SerializeField] private PlayerInteraction interaction;
        [SerializeField] private PlayerInputController input;
        [SerializeField] private GameObject prompt;
        [SerializeField] private TMP_Text keyText;
        [SerializeField] private TMP_Text labelText;
        private TMP_Text text;
        [Tooltip("Size of the [F] prompt on screen (1 = as authored, which covered too much of the view).")]
        [SerializeField, Range(.3f, 1)] private float promptScale = .65f;
        public float PromptScale => promptScale;
        private MineDemo.VFX.ContextPromptDisplay styledPrompt;
        public bool UsesStyledPrompt => styledPrompt != null;
        public string ShownAction => styledPrompt != null ? styledPrompt.labelText.text : labelText != null ? labelText.text : text != null ? text.text : null;
        private void AdoptStyledPrompt()
        {
            var prefab = FeedbackUILibrary.Instance != null ? FeedbackUILibrary.Instance.contextPrompt : null;
            if (prefab == null || prompt == null) return;
            var view = Instantiate(prefab, prompt.transform.parent, false); view.name = "Woodland Prompt";
            styledPrompt = view.GetComponentInChildren<MineDemo.VFX.ContextPromptDisplay>(true);
            if (styledPrompt == null) { Destroy(view); return; }
            var rt = (RectTransform)view.transform; rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0, 1);
            prompt.SetActive(false); prompt = view;
            keyText = styledPrompt.keyText; labelText = styledPrompt.labelText;
            styledPrompt.detailText.text = ""; styledPrompt.itemIcon.enabled = false;
            var socket = view.transform.Find("Action socket"); if (socket != null) socket.gameObject.SetActive(false);
            keyRim = view.transform.Find("Key rim"); keyFace = view.transform.Find("Key face");
        }
        private float fittedFor = -1; private string fittedLabel;
        private void FitStyledPrompt()
        {
            if (styledPrompt == null || labelText == null) return;
            if (fittedLabel == labelText.text && Mathf.Approximately(fittedFor, labelText.fontSize)) return;
            fittedLabel = labelText.text; fittedFor = labelText.fontSize;
            var root = (RectTransform)styledPrompt.transform;
            if (baseWidth < 0) { baseWidth = root.sizeDelta.x; baseLabel = labelText.rectTransform.sizeDelta.x; }
            labelText.textWrappingMode = TextWrappingModes.NoWrap; labelText.overflowMode = TextOverflowModes.Overflow;
            float wanted = Mathf.Max(labelText.GetPreferredValues(labelText.text, 9999, 9999).x,
                                     styledPrompt.detailText != null && styledPrompt.detailText.text.Length > 0 ? styledPrompt.detailText.GetPreferredValues(styledPrompt.detailText.text, 9999, 9999).x : 0) + 12;
            float extra = Mathf.Max(0, wanted - baseLabel), shift = extra * .5f - movedBy;
            root.sizeDelta = new Vector2(baseWidth + extra, root.sizeDelta.y);
            foreach (Transform child in root)
            {
                var r = child as RectTransform; if (r == null) continue;
                if (child == labelText.transform || (styledPrompt.detailText != null && child == styledPrompt.detailText.transform))
                    r.sizeDelta = new Vector2(baseLabel + extra, r.sizeDelta.y);
                else if (r.anchoredPosition.x < -1) r.anchoredPosition += new Vector2(-shift, 0);
                else if (r.anchoredPosition.x > 1) r.anchoredPosition += new Vector2(shift, 0);
            }
            movedBy = extra * .5f;
        }
        private float baseWidth = -1, baseLabel, movedBy;
        private Transform keyRim, keyFace;
        private void Awake() { AdoptStyledPrompt(); if (prompt != null) { text = prompt.GetComponentInChildren<TMP_Text>(true); prompt.transform.localScale = new Vector3(promptScale, promptScale, 1); prompt.SetActive(false); } }
        private void Update()
        {
            if (prompt == null) return;
            var target = interaction != null ? interaction.GetCurrentTarget() : null;
            string content = input != null && !input.GameplayBlocked ? target?.InteractionPrompt : null;
            content = Localize(content);
            bool show = !string.IsNullOrEmpty(content);
            if (prompt.activeSelf != show) prompt.SetActive(show);
            if (!show) return;
            if (target is Component component && Camera.main != null && prompt.transform is RectTransform rect &&
                rect.parent is RectTransform parent)
            {
                var viewport = Camera.main.WorldToViewportPoint(component.transform.position + Vector3.up * 1.0f);
                float w = rect.rect.width * promptScale, h = rect.rect.height * promptScale;
                if (viewport.z > 0)
                    rect.anchoredPosition = new Vector2(
                        Mathf.Clamp(viewport.x * parent.rect.width - w * .5f, 24, Mathf.Max(24, parent.rect.width - w - 24)),
                        -Mathf.Clamp((1 - viewport.y) * parent.rect.height - h, 24, Mathf.Max(24,parent.rect.height - h - 24)));
            }
            if (keyText != null && labelText != null)
            {
                int keyEnd = content.StartsWith("[") ? content.IndexOf(']') : -1;
                bool hasKey = keyEnd > 1;
                keyText.gameObject.SetActive(hasKey);
                if (keyRim != null) keyRim.gameObject.SetActive(hasKey);
                if (keyFace != null) keyFace.gameObject.SetActive(hasKey);
                if (hasKey)
                {
                    string key = content.Substring(1, keyEnd - 1);
                    if (keyText.text != key) keyText.text = key;
                }
                string label = hasKey ? content.Substring(keyEnd + 1).TrimStart() : content;
                if (labelText.text != label) labelText.text = label;
                FitStyledPrompt();
            }
            else if (text != null && text.text != content) text.text = content;
        }
        private void OnDisable() { if (prompt != null) prompt.SetActive(false); }
        private static string Localize(string value)
        {
            if (value == null) return null;
            return value.Replace("Checkout Customer", "Thanh toán cho khách").Replace("Cash Register", "Thu ngân")
                .Replace("Send Remaining Customers Away", "Mời khách còn lại rời đi").Replace("Return to Hub", "Trở về trạm")
                .Replace("Close the shop first.", "Hãy kết thúc phiên bán trước.").Replace("Open Shop", "Mở cửa hàng")
                .Replace("Close Shop", "Đóng cửa hàng").Replace("Pick Up", "Nhặt").Replace("Shop summary", "Tổng kết phiên bán");
        }
    }
}
