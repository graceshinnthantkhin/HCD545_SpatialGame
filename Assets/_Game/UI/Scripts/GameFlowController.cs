using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;

namespace LightsOut.UI
{
    /// <summary>
    /// Pause/Resume, Restart and Quit for the wrist menu.
    /// Pausing freezes time and audio and switches off locomotion, but UI pokes and rays keep working.
    /// </summary>
    public class GameFlowController : MonoBehaviour
    {
        readonly List<LocomotionProvider> m_DisabledProviders = new();

        public bool IsPaused => GameUIBridge.IsPaused;

        public void TogglePause() => SetPaused(!GameUIBridge.IsPaused);

        public void SetPaused(bool paused)
        {
            if (paused == GameUIBridge.IsPaused) return;

            Time.timeScale = paused ? 0f : 1f;
            AudioListener.pause = paused;

            if (paused)
            {
                m_DisabledProviders.Clear();
                foreach (var provider in FindObjectsByType<LocomotionProvider>(FindObjectsSortMode.None))
                {
                    if (!provider.enabled) continue;
                    provider.enabled = false;
                    m_DisabledProviders.Add(provider);
                }
            }
            else
            {
                foreach (var provider in m_DisabledProviders)
                    if (provider) provider.enabled = true;
                m_DisabledProviders.Clear();
            }

            GameUIBridge.SetPausedInternal(paused);
            TestSessionLogger.Log(paused ? "pause" : "resume");
        }

        public void Restart()
        {
            TestSessionLogger.Log("restart", GameUIBridge.Stage.ToString());
            Unfreeze();
            GameUIBridge.ResetRound();

            var scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
                SceneManager.LoadScene(scene.buildIndex);
            else
            {
#if UNITY_EDITOR
                // Scenes outside Build Settings (e.g. the UI test scene) can still be reloaded in the editor.
                UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                    scene.path, new LoadSceneParameters(LoadSceneMode.Single));
#else
                Debug.LogError($"[GameFlow] Can't restart: {scene.name} is not in Build Settings.");
#endif
            }
        }

        public void Quit()
        {
            TestSessionLogger.Log("quit", GameUIBridge.Stage.ToString());
            Unfreeze();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Unfreeze()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
        }

        void OnDestroy()
        {
            // Never leave the next scene (or the editor) frozen.
            if (GameUIBridge.IsPaused)
            {
                Unfreeze();
                GameUIBridge.SetPausedInternal(false);
            }
        }
    }
}
