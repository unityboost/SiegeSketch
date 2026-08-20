using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchCannonFireV4
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Gameplay/CannonDefense.cs";

        [MenuItem("Siege Sketch/Repair/009 - Patch Cannon Fire V4")]
        public static void Patch()
        {
            if (!File.Exists(TargetPath))
            {
                Debug.LogError(
                    "[Siege Sketch] CannonDefense.cs not found at: " + TargetPath);
                return;
            }

            string code = @"using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Squad;
using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// Prototype 0 cannon V4.
    ///
    /// Current scope:
    /// - targets only during Raid
    /// - acquires at 4.5 units
    /// - keeps target until 5.25 units
    /// - fires every 1.3 seconds
    /// - deals 35 damage directly to the targeted SoldierAgent
    ///
    /// Projectile visuals, muzzle flash and turret rotation come later.
    /// </summary>
    public sealed class CannonDefense : MonoBehaviour
    {
        [Header(""References"")]
        [SerializeField] private Transform squadRoot;
        [SerializeField] private RaidSessionManager sessionManager;

        [Header(""Targeting"")]
        [SerializeField, Min(0.1f)] private float acquisitionRange = 4.5f;
        [SerializeField, Min(0.1f)] private float retainRange = 5.25f;

        [Header(""Fire"")]
        [SerializeField, Min(0.1f)] private float damage = 35f;
        [SerializeField, Min(0.05f)] private float fireCooldown = 1.3f;

        [Header(""Debug"")]
        [SerializeField] private bool logTargetChanges;
        [SerializeField] private bool logShots = true;

        private Transform currentTarget;
        private float nextFireTime;

        public Transform CurrentTarget => currentTarget;
        public bool HasTarget => currentTarget != null;

        public float AcquisitionRange => acquisitionRange;
        public float RetainRange => retainRange;
        public float Damage => damage;
        public float FireCooldown => fireCooldown;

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

            if (!IsCurrentTargetValid())
            {
                SetTarget(FindBestTarget());
            }

            TryFire();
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

            SoldierAgent agent =
                currentTarget.GetComponent<SoldierAgent>();

            if (agent == null || agent.IsDead)
            {
                return false;
            }

            Vector3 delta =
                currentTarget.position - transform.position;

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
            float bestSqrDistance =
                acquisitionRange * acquisitionRange;

            for (int i = 0; i < squadRoot.childCount; i++)
            {
                Transform soldier = squadRoot.GetChild(i);

                if (!soldier.gameObject.activeInHierarchy)
                {
                    continue;
                }

                SoldierAgent agent =
                    soldier.GetComponent<SoldierAgent>();

                if (agent == null || agent.IsDead)
                {
                    continue;
                }

                Vector3 delta =
                    soldier.position - transform.position;

                delta.y = 0f;

                float sqrDistance =
                    delta.sqrMagnitude;

                if (sqrDistance > bestSqrDistance)
                {
                    continue;
                }

                bestSqrDistance = sqrDistance;
                bestTarget = soldier;
            }

            return bestTarget;
        }

        private void TryFire()
        {
            if (currentTarget == null ||
                Time.time < nextFireTime)
            {
                return;
            }

            SoldierAgent agent =
                currentTarget.GetComponent<SoldierAgent>();

            if (agent == null || agent.IsDead)
            {
                SetTarget(null);
                return;
            }

            nextFireTime =
                Time.time + fireCooldown;

            if (logShots)
            {
                Debug.Log(
                    $""[Siege Sketch] Cannon fires at {agent.name} for {damage:0} damage."",
                    this);
            }

            bool killed =
                agent.TakeDamage(damage);

            if (killed)
            {
                SetTarget(null);
            }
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
            acquisitionRange =
                Mathf.Max(0.1f, acquisitionRange);

            retainRange =
                Mathf.Max(acquisitionRange, retainRange);

            damage =
                Mathf.Max(0.1f, damage);

            fireCooldown =
                Mathf.Max(0.05f, fireCooldown);
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(
                transform.position,
                acquisitionRange);

            if (currentTarget != null)
            {
                Gizmos.DrawLine(
                    transform.position,
                    currentTarget.position);
            }
        }
#endif
    }
}
";

            File.WriteAllText(
                Path.GetFullPath(TargetPath),
                code);

            string verification =
                File.ReadAllText(Path.GetFullPath(TargetPath));

            if (!verification.Contains("fireCooldown") ||
                !verification.Contains("TakeDamage"))
            {
                Debug.LogError(
                    "[Siege Sketch] Cannon V4 patch verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] CannonDefense V4 fire patch applied in place. " +
                "Existing .meta/GUID preserved.");
        }
    }
}
