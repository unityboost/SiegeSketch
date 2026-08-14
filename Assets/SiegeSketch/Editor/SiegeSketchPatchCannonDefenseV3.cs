using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchCannonDefenseV3
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Gameplay/CannonDefense.cs";

        [MenuItem("Siege Sketch/Repair/004 - Patch CannonDefense V3")]
        public static void Patch()
        {
            if (!File.Exists(TargetPath))
            {
                Debug.LogError(
                    "[Siege Sketch] CannonDefense.cs not found at: " + TargetPath);
                return;
            }

            string code = @"using SiegeSketch.Runtime.Core;
using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// Prototype 0 cannon targeting V3.
    ///
    /// Rules:
    /// - targeting is active only while the session state is Raid
    /// - acquires the closest active soldier inside acquisitionRange
    /// - keeps a locked target until it leaves retainRange
    /// - only searches for a new target when the current one becomes invalid
    ///
    /// No projectile, damage or firing cooldown yet.
    /// </summary>
    public sealed class CannonDefense : MonoBehaviour
    {
        [Header(""References"")]
        [SerializeField] private Transform squadRoot;
        [SerializeField] private RaidSessionManager sessionManager;

        [Header(""Targeting"")]
        [SerializeField, Min(0.1f)] private float acquisitionRange = 4.5f;
        [SerializeField, Min(0.1f)] private float retainRange = 5.25f;

        [Header(""Debug"")]
        [SerializeField] private bool logTargetChanges;

        private Transform currentTarget;

        public Transform CurrentTarget => currentTarget;
        public bool HasTarget => currentTarget != null;
        public float AcquisitionRange => acquisitionRange;
        public float RetainRange => retainRange;

        private void Awake()
        {
            if (sessionManager == null)
            {
                sessionManager = FindObjectOfType<RaidSessionManager>();
            }

            retainRange = Mathf.Max(acquisitionRange, retainRange);
        }

        private void Update()
        {
            if (!IsRaidActive())
            {
                SetTarget(null);
                return;
            }

            if (IsCurrentTargetValid())
            {
                return;
            }

            SetTarget(FindBestTarget());
        }

        private bool IsRaidActive()
        {
            return sessionManager != null &&
                   sessionManager.CurrentState ==
                   RaidSessionManager.RaidState.Raid;
        }

        private bool IsCurrentTargetValid()
        {
            if (currentTarget == null ||
                !currentTarget.gameObject.activeInHierarchy)
            {
                return false;
            }

            Vector3 delta = currentTarget.position - transform.position;
            delta.y = 0f;

            return delta.sqrMagnitude <= retainRange * retainRange;
        }

        private Transform FindBestTarget()
        {
            if (squadRoot == null)
            {
                return null;
            }

            Transform bestTarget = null;
            float bestSqrDistance = acquisitionRange * acquisitionRange;

            for (int i = 0; i < squadRoot.childCount; i++)
            {
                Transform soldier = squadRoot.GetChild(i);

                if (!soldier.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector3 delta = soldier.position - transform.position;
                delta.y = 0f;

                float sqrDistance = delta.sqrMagnitude;

                if (sqrDistance > bestSqrDistance)
                {
                    continue;
                }

                bestSqrDistance = sqrDistance;
                bestTarget = soldier;
            }

            return bestTarget;
        }

        private void SetTarget(Transform newTarget)
        {
            if (newTarget == currentTarget)
            {
                return;
            }

            currentTarget = newTarget;

            if (!logTargetChanges)
            {
                return;
            }

            Debug.Log(
                currentTarget != null
                    ? $""[Siege Sketch] Cannon target acquired: {currentTarget.name}""
                    : ""[Siege Sketch] Cannon target lost."",
                this);
        }

        public void SetSquadRoot(Transform value)
        {
            squadRoot = value;
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            acquisitionRange = Mathf.Max(0.1f, acquisitionRange);
            retainRange = Mathf.Max(acquisitionRange, retainRange);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(transform.position, acquisitionRange);

            if (currentTarget != null)
            {
                Gizmos.DrawLine(transform.position, currentTarget.position);
            }
        }
#endif
    }
}
";

            File.WriteAllText(TargetPath, code);
            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh();

            Debug.Log(
                "[Siege Sketch] CannonDefense V3 patched in place. " +
                "Existing .meta/GUID preserved.");
        }
    }
}
