using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchCannonAimV5
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Gameplay/CannonDefense.cs";

        [MenuItem("Siege Sketch/Repair/015 - Patch Cannon Graybox Aim")]
        public static void Patch()
        {
            if (!File.Exists(TargetPath))
            {
                Debug.LogError(
                    "[Siege Sketch] CannonDefense.cs not found at: " +
                    TargetPath);
                return;
            }

            string code = @"using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Squad;
using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// P0 cannon defense.
    /// Stable target lock, logical damage, and simple graybox aiming.
    /// The visual model can later be replaced by a Blender cannon without
    /// changing the targeting/damage logic.
    /// </summary>
    public sealed class CannonDefense : MonoBehaviour
    {
        [Header(""References"")]
        [SerializeField] private Transform squadRoot;
        [SerializeField] private RaidSessionManager sessionManager;

        [Header(""Targeting"")]
        [SerializeField, Min(0.1f)] private float acquisitionRange = 4.5f;
        [SerializeField, Min(0.1f)] private float retainRange = 5.25f;

        [Header(""Combat"")]
        [SerializeField, Min(0f)] private float damage = 35f;
        [SerializeField, Min(0.05f)] private float fireCooldown = 1.3f;

        [Header(""Graybox Aim"")]
        [Tooltip(""Optional. Auto-finds a child named Turret if left empty."")]
        [SerializeField] private Transform turretTransform;

        [Tooltip(""Optional. Auto-finds a child named Barrel if left empty."")]
        [SerializeField] private Transform barrelTransform;

        [Tooltip(""Maximum horizontal aiming speed for the graybox cannon."")]
        [SerializeField, Min(1f)] private float aimTurnSpeed = 150f;

        [Tooltip(""Keep aiming horizontal during P0."")]
        [SerializeField] private bool horizontalAimOnly = true;

        [Header(""Debug"")]
        [SerializeField] private bool logTargetChanges = true;
        [SerializeField] private bool logShots = true;

        private Transform currentTarget;
        private float nextFireTime;

        public Transform CurrentTarget => currentTarget;
        public bool HasTarget => currentTarget != null;

        private void Awake()
        {
            AutoResolveVisualParts();
        }

        private void Update()
        {
            if (sessionManager == null ||
                sessionManager.CurrentState != RaidSessionManager.RaidState.Raid)
            {
                SetTarget(null);
                return;
            }

            ValidateOrAcquireTarget();

            if (currentTarget == null)
            {
                return;
            }

            UpdateAim();
            TryFire();
        }

        private void AutoResolveVisualParts()
        {
            if (turretTransform == null)
            {
                turretTransform = FindDeepChild(transform, ""Turret"");
            }

            if (barrelTransform == null)
            {
                barrelTransform = FindDeepChild(transform, ""Barrel"");
            }
        }

        private void ValidateOrAcquireTarget()
        {
            if (currentTarget != null)
            {
                SoldierAgent currentAgent =
                    currentTarget.GetComponent<SoldierAgent>();

                bool valid =
                    currentTarget.gameObject.activeInHierarchy &&
                    currentAgent != null &&
                    !currentAgent.IsDead &&
                    HorizontalDistance(
                        transform.position,
                        currentTarget.position) <= retainRange;

                if (valid)
                {
                    return;
                }

                SetTarget(null);
            }

            Transform bestTarget = FindClosestValidTarget(acquisitionRange);

            if (bestTarget != null)
            {
                SetTarget(bestTarget);
            }
        }

        private Transform FindClosestValidTarget(float range)
        {
            if (squadRoot == null)
            {
                return null;
            }

            Transform best = null;
            float bestSqrDistance = range * range;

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

                Vector3 delta =
                    agent.transform.position - transform.position;

                delta.y = 0f;

                float sqrDistance = delta.sqrMagnitude;

                if (sqrDistance <= bestSqrDistance)
                {
                    bestSqrDistance = sqrDistance;
                    best = agent.transform;
                }
            }

            return best;
        }

        private void UpdateAim()
        {
            AutoResolveVisualParts();

            Transform primary =
                turretTransform != null
                    ? turretTransform
                    : barrelTransform;

            if (primary == null ||
                currentTarget == null)
            {
                return;
            }

            Vector3 aimDirection =
                currentTarget.position - primary.position;

            if (horizontalAimOnly)
            {
                aimDirection.y = 0f;
            }

            if (aimDirection.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion targetRotation =
                Quaternion.LookRotation(
                    aimDirection.normalized,
                    Vector3.up);

            primary.rotation =
                Quaternion.RotateTowards(
                    primary.rotation,
                    targetRotation,
                    aimTurnSpeed * Time.deltaTime);

            // If Barrel is a sibling, rotate it too so the current graybox
            // reads as one cannon. If it is already under the Turret, the
            // parent rotation carries it automatically and we avoid double turn.
            if (barrelTransform != null &&
                barrelTransform != primary &&
                !barrelTransform.IsChildOf(primary))
            {
                Vector3 barrelDirection =
                    currentTarget.position - barrelTransform.position;

                if (horizontalAimOnly)
                {
                    barrelDirection.y = 0f;
                }

                if (barrelDirection.sqrMagnitude > 0.0001f)
                {
                    Quaternion barrelTargetRotation =
                        Quaternion.LookRotation(
                            barrelDirection.normalized,
                            Vector3.up);

                    barrelTransform.rotation =
                        Quaternion.RotateTowards(
                            barrelTransform.rotation,
                            barrelTargetRotation,
                            aimTurnSpeed * Time.deltaTime);
                }
            }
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

            if (agent == null ||
                agent.IsDead ||
                !currentTarget.gameObject.activeInHierarchy)
            {
                SetTarget(null);
                return;
            }

            nextFireTime =
                Time.time + fireCooldown;

            if (logShots)
            {
                Debug.Log(
                    ""[Siege Sketch] Cannon fires at "" +
                    currentTarget.name +
                    "" for "" +
                    damage +
                    "" damage."",
                    this);
            }

            agent.TakeDamage(damage);

            if (agent.IsDead)
            {
                SetTarget(null);
            }
        }

        private void SetTarget(Transform newTarget)
        {
            if (currentTarget == newTarget)
            {
                return;
            }

            if (logTargetChanges && currentTarget != null)
            {
                Debug.Log(
                    ""[Siege Sketch] Cannon target lost."",
                    this);
            }

            currentTarget = newTarget;

            if (logTargetChanges && currentTarget != null)
            {
                Debug.Log(
                    ""[Siege Sketch] Cannon target acquired: "" +
                    currentTarget.name,
                    this);
            }
        }

        private static float HorizontalDistance(
            Vector3 a,
            Vector3 b)
        {
            Vector3 delta = b - a;
            delta.y = 0f;
            return delta.magnitude;
        }

        private static Transform FindDeepChild(
            Transform root,
            string childName)
        {
            if (root == null)
            {
                return null;
            }

            for (int i = 0; i < root.childCount; i++)
            {
                Transform child = root.GetChild(i);

                if (child.name == childName)
                {
                    return child;
                }

                Transform nested =
                    FindDeepChild(child, childName);

                if (nested != null)
                {
                    return nested;
                }
            }

            return null;
        }
    }
}
";
            string fullPath = Path.GetFullPath(TargetPath);

            File.WriteAllText(fullPath, code);

            string verification = File.ReadAllText(fullPath);

            if (!verification.Contains("Graybox Aim") ||
                !verification.Contains("UpdateAim") ||
                !verification.Contains("Quaternion.RotateTowards"))
            {
                Debug.LogError(
                    "[Siege Sketch] Cannon graybox aim patch verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] Cannon graybox aiming patched in place. " +
                "Turret/Barrel are auto-resolved by name. Existing .meta/GUID preserved.");
        }
    }
}
