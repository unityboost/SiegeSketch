using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchTreasureChestV2
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Gameplay/TreasureChest.cs";

        [MenuItem("Siege Sketch/Repair/028 - Treasure Chest Physical Capture V2")]
        public static void Patch()
        {
            if (!File.Exists(TargetPath))
            {
                Debug.LogError(
                    "[Siege Sketch] TreasureChest.cs not found at: " +
                    TargetPath);
                return;
            }

            string code = @"using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Squad;
using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// P0 treasure chest V2 - physical capture.
    ///
    /// Victory is triggered when any living soldier physically reaches the
    /// chest area. If a chest collider exists, distance is measured from the
    /// soldier to the collider surface (ClosestPoint), not to the chest pivot.
    ///
    /// This avoids a mismatch with the path GoalZone / auto-lock system where
    /// the squad can visibly touch the chest while remaining too far from the
    /// chest transform center.
    /// </summary>
    public sealed class TreasureChest : MonoBehaviour
    {
        [Header(""References"")]
        [SerializeField] private RaidSessionManager sessionManager;
        [SerializeField] private Transform squadRoot;

        [Tooltip(""Optional. Auto-resolved from this object/children if empty."")]
        [SerializeField] private Collider chestCollider;

        [Header(""Capture"")]
        [Tooltip(""Extra horizontal tolerance around the chest collider surface."")]
        [SerializeField, Min(0.05f)] private float capturePadding = 0.32f;

        [Tooltip(""Fallback radius used only if the chest has no collider."")]
        [SerializeField, Min(0.1f)] private float fallbackCaptureRadius = 0.90f;

        [Header(""Debug"")]
        [SerializeField] private bool logVictory = true;

        private bool captured;

        public bool IsCaptured => captured;

        private void Awake()
        {
            ResolveCollider();
        }

        private void Update()
        {
            if (captured ||
                sessionManager == null ||
                squadRoot == null)
            {
                return;
            }

            if (sessionManager.CurrentState !=
                RaidSessionManager.RaidState.Raid)
            {
                return;
            }

            ResolveCollider();

            SoldierAgent[] agents =
                squadRoot.GetComponentsInChildren<SoldierAgent>(true);

            for (int i = 0; i < agents.Length; i++)
            {
                SoldierAgent agent = agents[i];

                if (agent == null ||
                    agent.IsDead ||
                    !agent.gameObject.activeInHierarchy)
                {
                    continue;
                }

                if (!HasReachedChest(agent.transform.position))
                {
                    continue;
                }

                captured = true;

                if (logVictory)
                {
                    Debug.Log(
                        ""[Siege Sketch] Treasure chest physically reached by "" +
                        agent.name +
                        "" -> VICTORY."",
                        this);
                }

                sessionManager.FinishRaid(true);
                return;
            }
        }

        public void ResetChest()
        {
            captured = false;
        }

        private bool HasReachedChest(Vector3 soldierPosition)
        {
            if (chestCollider != null &&
                chestCollider.enabled &&
                chestCollider.gameObject.activeInHierarchy)
            {
                Vector3 closest =
                    chestCollider.ClosestPoint(soldierPosition);

                Vector3 delta =
                    soldierPosition - closest;

                // P0 gameplay is planar: ignore model/pivot height.
                delta.y = 0f;

                return delta.sqrMagnitude <=
                    capturePadding * capturePadding;
            }

            Vector3 fallbackDelta =
                soldierPosition - transform.position;

            fallbackDelta.y = 0f;

            return fallbackDelta.sqrMagnitude <=
                fallbackCaptureRadius * fallbackCaptureRadius;
        }

        private void ResolveCollider()
        {
            if (chestCollider != null)
            {
                return;
            }

            chestCollider = GetComponent<Collider>();

            if (chestCollider == null)
            {
                chestCollider =
                    GetComponentInChildren<Collider>(true);
            }
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(
                transform.position,
                fallbackCaptureRadius);
        }
#endif
    }
}
";
            string fullPath = Path.GetFullPath(TargetPath);

            File.WriteAllText(fullPath, code);

            string verification = File.ReadAllText(fullPath);

            if (!verification.Contains("physical capture") ||
                !verification.Contains("ClosestPoint") ||
                !verification.Contains("FinishRaid(true)") ||
                !verification.Contains("capturePadding"))
            {
                Debug.LogError(
                    "[Siege Sketch] TreasureChest V2 verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] TreasureChest V2 installed in place. " +
                "Victory now uses physical proximity to the chest collider surface, " +
                "with a small planar capture padding. Existing .meta/GUID preserved.");
        }
    }
}
