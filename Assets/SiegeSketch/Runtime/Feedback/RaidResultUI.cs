using UnityEngine;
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
        [Header("References")]
        [SerializeField] private StarRatingSystem starRatingSystem;

        [Header("UI")]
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
                        ? "VICTORY"
                        : "DEFEAT";
            }

            if (starsText != null)
            {
                starsText.text =
                    result.victory
                        ? "STARS  " + result.stars + " / 3"
                        : "STARS  0 / 3";
            }

            if (survivorsText != null)
            {
                survivorsText.text =
                    "SURVIVORS  " +
                    result.aliveSoldiers +
                    " / " +
                    result.totalSoldiers;
            }

            if (timeText != null)
            {
                timeText.text =
                    result.victory
                        ? "TIME  " +
                          result.elapsedTime.ToString("0.0") +
                          " s"
                        : "TIME LEFT  " +
                          result.remainingTime.ToString("0.0") +
                          " s";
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
