using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif

namespace Escape.Flow
{
    /// <summary>
    /// Reloads the active scene cleanly, with an Editor fallback when not listed in Build Settings.
    /// </summary>
    public static class SceneReloader
    {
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
