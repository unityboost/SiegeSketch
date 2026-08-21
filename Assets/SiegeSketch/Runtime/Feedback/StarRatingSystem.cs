using System;
using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Gameplay;
using SiegeSketch.Runtime.Squad;
using UnityEngine;

namespace SiegeSketch.Runtime.Feedback
{
    /// <summary>
    /// P0 star rating.
    ///
    /// Victory is required for any star.
    /// Performance is a provisional weighted score:
    ///   70% survivor ratio + 30% remaining-time ratio.
    ///
    /// Thresholds are intentionally serialized so we can tune them after
    /// Fortress A/B/C playtests without changing code.
    /// </summary>
    public sealed class StarRatingSystem : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RaidSessionManager sessionManager;
        [SerializeField] private RaidTimer raidTimer;
        [SerializeField] private Transform squadRoot;

        [Header("P0 Scoring")]
        [SerializeField, Range(0f, 1f)] private float survivorWeight = 0.70f;
        [SerializeField, Range(0f, 1f)] private float timeWeight = 0.30f;
        [SerializeField, Range(0f, 1f)] private float twoStarThreshold = 0.45f;
        [SerializeField, Range(0f, 1f)] private float threeStarThreshold = 0.75f;

        public event Action<ResultData> ResultCalculated;

        public ResultData LastResult { get; private set; }

        [Serializable]
        public struct ResultData
        {
            public bool victory;
            public int stars;
            public int aliveSoldiers;
            public int totalSoldiers;
            public float remainingTime;
            public float elapsedTime;
            public float survivorRatio;
            public float remainingTimeRatio;
            public float performanceScore;
        }

        private void OnEnable()
        {
            if (sessionManager != null)
            {
                sessionManager.RaidFinished += HandleRaidFinished;
            }
        }

        private void OnDisable()
        {
            if (sessionManager != null)
            {
                sessionManager.RaidFinished -= HandleRaidFinished;
            }
        }

        private void HandleRaidFinished(bool victory)
        {
            ResultData result = Calculate(victory);
            LastResult = result;

            Debug.Log(
                "[Siege Sketch] Result calculated: " +
                (victory ? "VICTORY" : "DEFEAT") +
                " | Stars=" + result.stars +
                " | Survivors=" + result.aliveSoldiers + "/" + result.totalSoldiers +
                " | TimeLeft=" + result.remainingTime.ToString("0.0") +
                " | Score=" + result.performanceScore.ToString("0.00"),
                this);

            ResultCalculated?.Invoke(result);
        }

        private ResultData Calculate(bool victory)
        {
            int total = 0;
            int alive = 0;

            if (squadRoot != null)
            {
                SoldierAgent[] agents =
                    squadRoot.GetComponentsInChildren<SoldierAgent>(true);

                total = agents.Length;

                for (int i = 0; i < agents.Length; i++)
                {
                    SoldierAgent agent = agents[i];

                    if (agent != null &&
                        !agent.IsDead &&
                        agent.gameObject.activeInHierarchy)
                    {
                        alive++;
                    }
                }
            }

            float survivorRatio =
                total > 0
                    ? Mathf.Clamp01((float)alive / total)
                    : 0f;

            float remaining =
                raidTimer != null
                    ? Mathf.Max(0f, raidTimer.RemainingTime)
                    : 0f;

            float elapsed =
                raidTimer != null
                    ? Mathf.Max(0f, raidTimer.ElapsedTime)
                    : 0f;

            float timeRatio =
                raidTimer != null && raidTimer.TimeLimit > 0f
                    ? Mathf.Clamp01(remaining / raidTimer.TimeLimit)
                    : 0f;

            float normalizedWeight =
                Mathf.Max(0.0001f, survivorWeight + timeWeight);

            float performance =
                Mathf.Clamp01(
                    (survivorRatio * survivorWeight +
                     timeRatio * timeWeight) /
                    normalizedWeight);

            int stars = 0;

            if (victory)
            {
                stars = 1;

                if (performance >= twoStarThreshold)
                {
                    stars = 2;
                }

                if (performance >= threeStarThreshold)
                {
                    stars = 3;
                }
            }

            return new ResultData
            {
                victory = victory,
                stars = stars,
                aliveSoldiers = alive,
                totalSoldiers = total,
                remainingTime = remaining,
                elapsedTime = elapsed,
                survivorRatio = survivorRatio,
                remainingTimeRatio = timeRatio,
                performanceScore = performance
            };
        }
    }
}
