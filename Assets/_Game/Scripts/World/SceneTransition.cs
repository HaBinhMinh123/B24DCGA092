using UnityEngine;
using UnityEngine.SceneManagement;
using MineDemo.Progression;

namespace MineDemo.World
{
    public static class SceneTransition
    {
        private static bool loading;
        public static bool IsLoading => loading;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetLoading() => loading = false;

        public static bool TryEnterHub(SceneFlowDefinition flow, HubEntryMode mode, System.Action<bool> finished = null)
        {
            if (flow == null) return false;
            var session = GameSession.EnsureInstance();
            var previous = session.HubEntry;
            session.SetHubEntry(mode);
            if (TryLoad(flow.HubScene, success => { if (!success && session != null) session.SetHubEntry(previous); finished?.Invoke(success); })) return true;
            session.SetHubEntry(previous);
            return false;
        }

        public static bool TryLoad(string scenePath, System.Action<bool> finished = null)
        {
            if (loading) return false;
            if (string.IsNullOrWhiteSpace(scenePath) || !Application.CanStreamedLevelBeLoaded(scenePath))
            {
                Debug.LogError("Scene is missing from the active Build Profile: " + scenePath);
                return false;
            }
            loading = true;
            void Complete(bool success) { loading = false; finished?.Invoke(success); }
            var curtain = SceneTransitionCurtain.Instance;
            if (curtain != null)
            {
                if (curtain.TryPlay(() => StartLoad(scenePath), Complete, scenePath)) return true;
                loading = false; return false;
            }
            var operation = StartLoad(scenePath);
            if (operation != null) { operation.completed += _ => Complete(true); return true; }
            loading = false; return false;
        }
        private static AsyncOperation StartLoad(string path)
        {
            try { return SceneManager.LoadSceneAsync(path, LoadSceneMode.Single); }
            catch (System.Exception exception)
            {
                Debug.LogException(exception);
                return null;
            }
        }
    }
}
