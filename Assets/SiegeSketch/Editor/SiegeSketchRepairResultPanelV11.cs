using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchRepairResultPanelV11
    {
        private const string RuntimePath =
            "Assets/SiegeSketch/Runtime/Feedback/RaidResultUI.cs";

        [MenuItem("Siege Sketch/Repair/029 - Fix Result Panel Event Subscription")]
        public static void Repair()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogWarning(
                    "[Siege Sketch] Stop Play Mode before applying Result Panel repair.");
                return;
            }

            GameObject panel = FindInactiveSceneObject("RaidResultPanel");

            if (panel == null)
            {
                Debug.LogError(
                    "[Siege Sketch] RaidResultPanel not found in the active scene.");
                return;
            }

            // The controller must remain active so OnEnable can subscribe to
            // StarRatingSystem.ResultCalculated.
            panel.SetActive(true);

            CanvasGroup group =
                panel.GetComponent<CanvasGroup>();

            if (group == null)
            {
                group = panel.AddComponent<CanvasGroup>();
            }

            // Hidden at rest, but the GameObject/component remain active.
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            EditorUtility.SetDirty(panel);
            EditorUtility.SetDirty(group);

            EditorSceneManager.MarkSceneDirty(
                SceneManager.GetActiveScene());

            if (!File.Exists(RuntimePath))
            {
                Debug.LogError(
                    "[Siege Sketch] RaidResultUI.cs not found at: " +
                    RuntimePath);
                return;
            }

            string code = @"using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace SiegeSketch.Runtime.Feedback
{
    /// <summary>
    /// P0 result overlay V1.1.
    ///
    /// IMPORTANT:
    /// The GameObject hosting this component stays ACTIVE at all times so it can
    /// subscribe to StarRatingSystem.ResultCalculated. Visibility is controlled
    /// with CanvasGroup instead of SetActive(false).
    /// </summary>
    public sealed class RaidResultUI : MonoBehaviour
    {
        [Header(""References"")]
        [SerializeField] private StarRatingSystem starRatingSystem;

        [Header(""UI"")]
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Text titleText;
        [SerializeField] private Text starsText;
        [SerializeField] private Text survivorsText;
        [SerializeField] private Text timeText;
        [SerializeField] private Button retryButton;

        private void Awake()
        {
            if (canvasGroup == null)
            {
                canvasGroup = GetComponent<CanvasGroup>();

                if (canvasGroup == null)
                {
                    canvasGroup = gameObject.AddComponent<CanvasGroup>();
                }
            }

            HideImmediate();

            if (retryButton != null)
            {
                retryButton.onClick.RemoveListener(Retry);
                retryButton.onClick.AddListener(Retry);
            }
        }

        private void OnEnable()
        {
            if (starRatingSystem != null)
            {
                starRatingSystem.ResultCalculated += HandleResultCalculated;
            }
        }

        private void OnDisable()
        {
            if (starRatingSystem != null)
            {
                starRatingSystem.ResultCalculated -= HandleResultCalculated;
            }
        }

        private void HandleResultCalculated(
            StarRatingSystem.ResultData result)
        {
            ShowImmediate();

            if (titleText != null)
            {
                titleText.text =
                    result.victory
                        ? ""VICTORY""
                        : ""DEFEAT"";
            }

            if (starsText != null)
            {
                starsText.text =
                    result.victory
                        ? ""STARS  "" + result.stars + "" / 3""
                        : ""STARS  0 / 3"";
            }

            if (survivorsText != null)
            {
                survivorsText.text =
                    ""SURVIVORS  "" +
                    result.aliveSoldiers +
                    "" / "" +
                    result.totalSoldiers;
            }

            if (timeText != null)
            {
                timeText.text =
                    result.victory
                        ? ""TIME  "" +
                          result.elapsedTime.ToString(""0.0"") +
                          "" s""
                        : ""TIME LEFT  "" +
                          result.remainingTime.ToString(""0.0"") +
                          "" s"";
            }
        }

        private void HideImmediate()
        {
            if (canvasGroup == null)
            {
                return;
            }

            canvasGroup.alpha = 0f;
            canvasGroup.interactable = false;
            canvasGroup.blocksRaycasts = false;
        }

        private void ShowImmediate()
        {
            if (canvasGroup == null)
            {
                return;
            }

            canvasGroup.alpha = 1f;
            canvasGroup.interactable = true;
            canvasGroup.blocksRaycasts = true;
        }

        public void Retry()
        {
            Scene activeScene =
                SceneManager.GetActiveScene();

            SceneManager.LoadScene(activeScene.buildIndex);
        }
    }
}
";
            string fullPath = Path.GetFullPath(RuntimePath);

            File.WriteAllText(fullPath, code);

            string verify = File.ReadAllText(fullPath);

            if (!verify.Contains("CanvasGroup") ||
                !verify.Contains("ResultCalculated += HandleResultCalculated") ||
                verify.Contains("panelRoot.SetActive(false)"))
            {
                Debug.LogError(
                    "[Siege Sketch] Result Panel V1.1 verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                RuntimePath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] Result Panel V1.1 fixed. " +
                "RaidResultPanel stays active and hidden via CanvasGroup, " +
                "so it can receive ResultCalculated and appear on victory/defeat.");
        }

        private static GameObject FindInactiveSceneObject(string objectName)
        {
            Transform[] transforms =
                Resources.FindObjectsOfTypeAll<Transform>();

            Scene activeScene =
                SceneManager.GetActiveScene();

            for (int i = 0; i < transforms.Length; i++)
            {
                Transform t = transforms[i];

                if (t == null ||
                    t.name != objectName ||
                    t.gameObject.scene != activeScene)
                {
                    continue;
                }

                return t.gameObject;
            }

            return null;
        }
    }
}
