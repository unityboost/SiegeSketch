using SiegeSketch.Runtime.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// Small Prototype 0 bridge used by the generated UI.
    /// Keeps UI button wiring outside the core session manager.
    /// </summary>
    public sealed class PrototypeRaidControls : MonoBehaviour
    {
        [SerializeField] private RaidSessionManager sessionManager;

        public void LaunchRaid()
        {
            if (sessionManager == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Cannot launch raid: RaidSessionManager is missing.",
                    this);

                return;
            }

            if (!sessionManager.TryStartRaid())
            {
                Debug.LogWarning(
                    "[Siege Sketch] RAID ignored: draw a valid path first.",
                    this);
            }
        }

        public void Retry()
        {
            Scene activeScene = SceneManager.GetActiveScene();

            if (string.IsNullOrEmpty(activeScene.name))
            {
                Debug.LogError(
                    "[Siege Sketch] Cannot retry: active scene has no valid name.",
                    this);

                return;
            }

            SceneManager.LoadScene(activeScene.name);
        }
    }
}
