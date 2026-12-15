using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace Escape.Flow
{
    /// <summary>
    /// Reloads the active scene cleanly in builds and the Editor.
    /// </summary>
    public static class SceneReloader
    {
        private static bool _pendingShutterOpen;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            _pendingShutterOpen = false;
        }

        public static void MarkPendingShutterOpen()
        {
            _pendingShutterOpen = true;
        }

        public static bool ConsumePendingShutterOpen()
        {
            bool pending = _pendingShutterOpen;
            _pendingShutterOpen = false;
            return pending;
        }

        public static void ClearPendingShutterOpen()
        {
            _pendingShutterOpen = false;
        }

        public static void ReloadActiveScene()
        {
            Scene active = SceneManager.GetActiveScene();
            if (active.buildIndex >= 0)
            {
                SceneManager.LoadScene(active.buildIndex, LoadSceneMode.Single);
                return;
            }

#if UNITY_EDITOR
            if (!string.IsNullOrEmpty(active.path))
            {
                EditorSceneManager.LoadSceneInPlayMode(active.path, new LoadSceneParameters(LoadSceneMode.Single));
                return;
            }
#endif
            SceneManager.LoadScene(active.name, LoadSceneMode.Single);
        }
    }
}
