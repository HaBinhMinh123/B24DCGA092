using System;
using System.Collections;
using System.Collections.Generic;
using MineDemo.Player;
using MineDemo.UI;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MineDemo.World
{
    [DisallowMultipleComponent]
    public sealed class SceneTransitionCurtain : MonoBehaviour
    {
        [SerializeField] private CanvasGroup curtain;
        [SerializeField, Min(0)] private float fadeOutDuration = .28f;
        [SerializeField, Min(0)] private float fadeInDuration = .38f;
        [Header("Codex hunter loading screens (shown under the curtain by destination)")]
        [SerializeField] private GameObject intoWoods;
        [SerializeField] private GameObject campfire;
        [SerializeField] private GameObject homecoming;
        [SerializeField] private GameObject[] plainOnly;
        [SerializeField, Min(0)] private float minimumShow = 1.1f;
        private GameObject shown;
        public GameObject LoadingScreen => shown;
        private readonly List<PlayerInputController> lockedPlayers = new List<PlayerInputController>();
        private Action<bool> completed;
        private bool primary;
        public static SceneTransitionCurtain Instance { get; private set; }
        public bool IsBusy { get; private set; }
        public float Opacity => curtain != null ? curtain.alpha : 0;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetInstance() => Instance = null;
        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this; primary = true; DontDestroyOnLoad(gameObject);
            SetOpacity(0); SceneManager.sceneLoaded += OnSceneLoaded;
        }
        private void SetOpacity(float alpha)
        {
            if (curtain == null) return;
            curtain.alpha = alpha; curtain.blocksRaycasts = IsBusy; curtain.interactable = false;
        }
        private void LockPlayers()
        {
            foreach (var input in FindObjectsByType<PlayerInputController>(FindObjectsSortMode.None))
                if (!lockedPlayers.Contains(input)) { lockedPlayers.Add(input); input.SetGameplayBlocked(this,true); }
        }
        private void OnSceneLoaded(Scene scene, LoadSceneMode mode) { if (IsBusy) LockPlayers(); }
        public bool TryPlay(Func<AsyncOperation> load, Action<bool> done) => TryPlay(load, done, null);
        public bool TryPlay(Func<AsyncOperation> load, Action<bool> done, string destination)
        {
            if (!primary || IsBusy || curtain == null || load == null) return false;
            IsBusy = true; completed = done; SetOpacity(0); LockPlayers(); ShowScreen(destination);
            StartCoroutine(Play(load)); return true;
        }
        private IEnumerator Fade(float from,float to,float duration)
        {
            if (PanelMotion.ReduceMotion || duration <= 0) { SetOpacity(to); yield break; }
            for (float elapsed=0; elapsed<duration; elapsed+=Time.unscaledDeltaTime)
            { SetOpacity(Mathf.Lerp(from,to,Mathf.SmoothStep(0,1,elapsed/duration))); yield return null; }
            SetOpacity(to);
        }
        private IEnumerator Play(Func<AsyncOperation> load)
        {
            yield return Fade(0,1,fadeOutDuration);
            float covered=Time.unscaledTime;
            var operation=load();
            if (operation != null) { while (!operation.isDone) yield return null; LockPlayers(); yield return null; }
            if (shown != null) while (Time.unscaledTime-covered<minimumShow) yield return null;
            yield return Fade(1,0,fadeInDuration);
            Finish(operation != null);
        }
        private void ShowScreen(string destination)
        {
            shown=null;
            if (!string.IsNullOrEmpty(destination))
            {
                string d=destination.ToLowerInvariant();
                shown=d.Contains("hunt")?intoWoods:d.Contains("home")?campfire:homecoming;
            }
            foreach (var screen in new[]{intoWoods,campfire,homecoming}) if (screen != null) screen.SetActive(screen==shown);
            if (plainOnly != null) foreach (var g in plainOnly) if (g != null) g.SetActive(shown==null);
        }
        private void Finish(bool success)
        {
            IsBusy=false; SetOpacity(0);
            foreach (var screen in new[]{intoWoods,campfire,homecoming}) if (screen != null) screen.SetActive(false);
            foreach (var input in lockedPlayers) if (input != null) input.SetGameplayBlocked(this,false);
            lockedPlayers.Clear(); var done=completed; completed=null; done?.Invoke(success);
        }
        private void OnDestroy()
        {
            if (!primary) return;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            if (IsBusy) Finish(false);
            if (Instance == this) Instance=null;
        }
    }
}
