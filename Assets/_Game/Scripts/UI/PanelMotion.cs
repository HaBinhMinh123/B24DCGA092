using System;
using System.Collections;
using UnityEngine;

namespace MineDemo.UI
{
    [RequireComponent(typeof(CanvasGroup))]
    public sealed class PanelMotion : MonoBehaviour
    {
        public static bool ReduceMotion { get; set; }

        [SerializeField, Range(0.05f, 0.5f)] private float duration = 0.22f;
        [SerializeField, Range(0, 40)] private float risePixels = 16f;
        [SerializeField] private GameObject backdrop;
        [SerializeField] private CanvasGroup backdropGroup;
        [Header("Optional window content; keep the full-screen backdrop stationary")]
        [SerializeField] private RectTransform content;
        [SerializeField, Range(.85f,1f)] private float openingScale=.96f;

        private CanvasGroup group;
        private RectTransform rect;
        private Vector2 restingPosition;
        private Vector3 restingScale;
        private RectTransform AnimatedRect => content != null ? content : rect;
        private Coroutine running;

        private void Awake()
        {
            group = GetComponent<CanvasGroup>();
            rect = GetComponent<RectTransform>();
            restingPosition = AnimatedRect.anchoredPosition;
            restingScale = AnimatedRect.localScale;
        }

        private void OnEnable() => Show();
        public void Offset(Vector2 delta)
        {
            if (rect == null) Awake();
            if (content != null) { rect.anchoredPosition += delta; return; }
            restingPosition += delta; rect.anchoredPosition += delta;
        }
        public void RefreshLayout()
        {
            if(group==null)Awake();
            if(running!=null)StopCoroutine(running);running=null;
            restingPosition=AnimatedRect.anchoredPosition;AnimatedRect.localScale=restingScale;
            group.alpha=1;group.interactable=group.blocksRaycasts=true;
            if(backdropGroup!=null)backdropGroup.alpha=1;
        }
        public void Show()
        {
            if (group == null) Awake();
            rect.SetAsLastSibling();
            if (running != null) StopCoroutine(running);
            if (backdrop != null) backdrop.SetActive(true);
            if (ReduceMotion)
            {
                group.alpha = 1f;
                if (backdropGroup != null) backdropGroup.alpha = 1f;
                group.interactable = group.blocksRaycasts = true;
                AnimatedRect.anchoredPosition = restingPosition;
                AnimatedRect.localScale = restingScale;
                running = null;
                return;
            }
            running = StartCoroutine(Animate(true, null));
        }

        private void OnDisable()
        {
            if (running != null) StopCoroutine(running);
            running = null;
            if (rect != null) { AnimatedRect.anchoredPosition = restingPosition; AnimatedRect.localScale=restingScale; }
            if (backdrop != null) backdrop.SetActive(false);
        }

        public void Hide(Action onHidden)
        {
            if (!isActiveAndEnabled) { onHidden?.Invoke(); return; }
            if (running != null) StopCoroutine(running);
            if (ReduceMotion)
            {
                group.alpha = 0f;
                if (backdropGroup != null) backdropGroup.alpha = 0f;
                group.interactable = group.blocksRaycasts = false;
                running = null;
                onHidden?.Invoke();
                return;
            }
            running = StartCoroutine(Animate(false, onHidden));
        }

        private IEnumerator Animate(bool showing, Action done)
        {
            float startAlpha = group.alpha;
            float endAlpha = showing ? 1f : 0f;
            Vector2 startPosition = AnimatedRect.anchoredPosition;
            Vector3 startScale=AnimatedRect.localScale;
            Vector3 endScale=restingScale*(showing||content==null?1f:openingScale);
            Vector2 endPosition = restingPosition + (showing || ReduceMotion ? Vector2.zero : Vector2.down * risePixels);
            if (showing)
            {
                startAlpha = 0f;
                startPosition = restingPosition + (ReduceMotion ? Vector2.zero : Vector2.down * risePixels);
                startScale=restingScale*(content!=null&&!ReduceMotion?openingScale:1f);
            }
            group.alpha = startAlpha;
            AnimatedRect.anchoredPosition=startPosition;
            AnimatedRect.localScale=startScale;
            if (backdropGroup != null) backdropGroup.alpha = startAlpha;
            group.interactable = false;
            group.blocksRaycasts = showing;
            float elapsed = 0f;
            float started=Time.realtimeSinceStartup;
            while (elapsed < duration)
            {
                elapsed = Time.realtimeSinceStartup-started;
                float t = Mathf.Clamp01(elapsed / duration);
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                group.alpha = Mathf.Lerp(startAlpha, endAlpha, eased);
                if (backdropGroup != null) backdropGroup.alpha = group.alpha;
                if (!ReduceMotion)
                {
                    AnimatedRect.anchoredPosition = Vector2.Lerp(startPosition, endPosition, eased);
                    if(content!=null)AnimatedRect.localScale=Vector3.Lerp(startScale,endScale,eased);
                }
                yield return null;
            }
            group.alpha = endAlpha;
            if (backdropGroup != null) backdropGroup.alpha = endAlpha;
            AnimatedRect.anchoredPosition = restingPosition;
            AnimatedRect.localScale=restingScale;
            group.interactable = showing;
            group.blocksRaycasts = showing;
            running = null;
            done?.Invoke();
        }
    }
}
