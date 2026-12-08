using System.Collections;
using MineDemo.Progression;
using MineDemo.VFX;
using UnityEngine;

namespace MineDemo.UI
{
    [DisallowMultipleComponent]
    public sealed class MainMenuContinue : MonoBehaviour
    {
        public HunterMainMenuDisplay view;
        public bool Available { get; private set; }
        public string ShownSummary { get; private set; }
        private SaveGame.Data save;
        private bool loading;

        private void Start()
        {
            if (view == null) view = GetComponentInChildren<HunterMainMenuDisplay>(true);
            Refresh();
            if (view != null && view.continueButton != null) view.continueButton.onClick.AddListener(ContinueGame);
        }

        private void OnDestroy() { if (view != null && view.continueButton != null) view.continueButton.onClick.RemoveListener(ContinueGame); }

        public void Refresh()
        {
            Available = SaveGame.TryRead(out save);
            ShownSummary = Available ? SaveGame.Summary(save) : "";
            if (view != null) view.SetContinueState(Available, ShownSummary);
        }

        public void ContinueGame()
        {
            if (loading || !Available || save == null) return;
            loading = true;
            if (view != null) view.SetLoading(true);
            StartCoroutine(Go());
        }

        private IEnumerator Go()
        {
            var fade = view != null ? view.sceneFade : null;
            if (fade != null)
            {
                fade.blocksRaycasts = true;
                for (float t = 0; t < .35f; t += Time.unscaledDeltaTime) { fade.alpha = t / .35f; yield return null; }
                fade.alpha = 1;
            }
            if (!SaveGame.Continue(save, ok => { if (!ok) Failed(); }))
                Failed();
        }

        private void Failed()
        {
            loading = false;
            if (view != null) { view.SetLoading(false); if (view.sceneFade != null) { view.sceneFade.alpha = 0; view.sceneFade.blocksRaycasts = false; } }
            Refresh();
        }
    }
}
