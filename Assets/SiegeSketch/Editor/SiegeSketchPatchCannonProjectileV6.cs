using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchCannonProjectileV6
    {
        private const string CannonPath =
            "Assets/SiegeSketch/Runtime/Gameplay/CannonDefense.cs";

        private const string ProjectilePath =
            "Assets/SiegeSketch/Runtime/Gameplay/CannonProjectile.cs";

        [MenuItem("Siege Sketch/Repair/016 - Add Cannon Projectile V6")]
        public static void Patch()
        {
            if (!File.Exists(CannonPath))
            {
                Debug.LogError(
                    "[Siege Sketch] CannonDefense.cs not found at: " +
                    CannonPath);
                return;
            }

            string projectileCode = @"using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// Lightweight P0 cannon projectile.
    /// Tracks the assigned soldier while alive, applies damage on impact,
    /// then expands briefly as a simple graybox impact flash.
    /// </summary>
    public sealed class CannonProjectile : MonoBehaviour
    {
        private Transform target;
        private SiegeSketch.Runtime.Squad.SoldierAgent targetAgent;

        private float damage;
        private float speed;
        private float hitRadius;
        private float impactDuration;

        private Vector3 lastTargetPosition;
        private bool impacted;
        private float impactTimer;
        private Vector3 flightScale;

        public void Initialize(
            Transform newTarget,
            float newDamage,
            float newSpeed,
            float newHitRadius,
            float newImpactDuration)
        {
            target = newTarget;
            targetAgent =
                target != null
                    ? target.GetComponent<SiegeSketch.Runtime.Squad.SoldierAgent>()
                    : null;

            damage = newDamage;
            speed = Mathf.Max(0.1f, newSpeed);
            hitRadius = Mathf.Max(0.02f, newHitRadius);
            impactDuration = Mathf.Max(0.03f, newImpactDuration);

            flightScale = transform.localScale;

            if (target != null)
            {
                lastTargetPosition = GetTargetPoint(target);
            }
            else
            {
                lastTargetPosition =
                    transform.position + transform.forward * 2f;
            }
        }

        private void Update()
        {
            if (impacted)
            {
                UpdateImpactFlash();
                return;
            }

            if (target != null &&
                target.gameObject.activeInHierarchy)
            {
                lastTargetPosition = GetTargetPoint(target);
            }

            Vector3 toTarget =
                lastTargetPosition - transform.position;

            float distance = toTarget.magnitude;
            float step = speed * Time.deltaTime;

            if (distance <= hitRadius || step >= distance)
            {
                transform.position = lastTargetPosition;
                Impact();
                return;
            }

            if (distance > 0.0001f)
            {
                Vector3 direction = toTarget / distance;

                transform.position += direction * step;
                transform.rotation =
                    Quaternion.LookRotation(direction, Vector3.up);
            }
        }

        private void Impact()
        {
            if (impacted)
            {
                return;
            }

            impacted = true;
            impactTimer = 0f;

            if (targetAgent != null &&
                !targetAgent.IsDead &&
                targetAgent.gameObject.activeInHierarchy)
            {
                targetAgent.TakeDamage(damage);
            }

            TrailRenderer trail =
                GetComponent<TrailRenderer>();

            if (trail != null)
            {
                trail.emitting = false;
            }
        }

        private void UpdateImpactFlash()
        {
            impactTimer += Time.deltaTime;

            float t =
                Mathf.Clamp01(impactTimer / impactDuration);

            float scale =
                Mathf.Lerp(1f, 2.8f, t);

            transform.localScale =
                flightScale * scale;

            if (impactTimer >= impactDuration)
            {
                Destroy(gameObject);
            }
        }

        private static Vector3 GetTargetPoint(Transform targetTransform)
        {
            // Aim roughly at the soldier's body center rather than the feet.
            return targetTransform.position + Vector3.up * 0.35f;
        }
    }
}
";
            string cannonCode = @"using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Squad;
using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// P0 cannon defense.
    /// Stable target lock, graybox aiming and visible projectile damage.
    /// The future Blender cannon can replace the visuals without changing
    /// targeting/combat rules.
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

        [Tooltip(""Optional. Auto-finds a child named Muzzle if present."")]
        [SerializeField] private Transform muzzleTransform;

        [Tooltip(""Maximum horizontal aiming speed for the graybox cannon."")]
        [SerializeField, Min(1f)] private float aimTurnSpeed = 150f;

        [Tooltip(""Keep aiming horizontal during P0."")]
        [SerializeField] private bool horizontalAimOnly = true;

        [Header(""Projectile"")]
        [SerializeField, Min(0.1f)] private float projectileSpeed = 10f;
        [SerializeField, Min(0.03f)] private float projectileSize = 0.16f;
        [SerializeField, Min(0.02f)] private float projectileHitRadius = 0.16f;
        [SerializeField, Min(0.03f)] private float impactFlashDuration = 0.12f;
        [SerializeField, Min(0f)] private float muzzleForwardOffset = 0.72f;
        [SerializeField] private Color projectileColor =
            new Color(1f, 0.48f, 0.08f, 1f);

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

            if (muzzleTransform == null)
            {
                muzzleTransform = FindDeepChild(transform, ""Muzzle"");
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

            Transform bestTarget =
                FindClosestValidTarget(acquisitionRange);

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
                    ""[Siege Sketch] Cannon launches projectile at "" +
                    currentTarget.name +
                    "" for "" +
                    damage +
                    "" damage."",
                    this);
            }

            LaunchProjectile(currentTarget);
        }

        private void LaunchProjectile(Transform target)
        {
            AutoResolveVisualParts();

            Vector3 spawnPosition = GetMuzzlePosition();
            Quaternion spawnRotation = GetMuzzleRotation(target, spawnPosition);

            GameObject projectile =
                GameObject.CreatePrimitive(PrimitiveType.Sphere);

            projectile.name = ""CannonProjectile"";
            projectile.transform.position = spawnPosition;
            projectile.transform.rotation = spawnRotation;
            projectile.transform.localScale =
                Vector3.one * projectileSize;

            Collider collider =
                projectile.GetComponent<Collider>();

            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer renderer =
                projectile.GetComponent<Renderer>();

            Material projectileMaterial =
                CreateProjectileMaterial();

            if (renderer != null &&
                projectileMaterial != null)
            {
                renderer.material = projectileMaterial;
            }

            TrailRenderer trail =
                projectile.AddComponent<TrailRenderer>();

            trail.time = 0.16f;
            trail.startWidth = projectileSize * 0.72f;
            trail.endWidth = projectileSize * 0.08f;
            trail.minVertexDistance = 0.03f;
            trail.shadowCastingMode =
                UnityEngine.Rendering.ShadowCastingMode.Off;
            trail.receiveShadows = false;

            if (projectileMaterial != null)
            {
                trail.material = projectileMaterial;
            }

            CannonProjectile projectileLogic =
                projectile.AddComponent<CannonProjectile>();

            projectileLogic.Initialize(
                target,
                damage,
                projectileSpeed,
                projectileHitRadius,
                impactFlashDuration);
        }

        private Vector3 GetMuzzlePosition()
        {
            if (muzzleTransform != null)
            {
                return muzzleTransform.position;
            }

            if (barrelTransform != null)
            {
                return
                    barrelTransform.position +
                    barrelTransform.forward * muzzleForwardOffset;
            }

            if (turretTransform != null)
            {
                return
                    turretTransform.position +
                    turretTransform.forward * muzzleForwardOffset;
            }

            return
                transform.position +
                transform.forward * muzzleForwardOffset +
                Vector3.up * 0.5f;
        }

        private Quaternion GetMuzzleRotation(
            Transform target,
            Vector3 spawnPosition)
        {
            Vector3 direction =
                target.position + Vector3.up * 0.35f - spawnPosition;

            if (direction.sqrMagnitude < 0.0001f)
            {
                return transform.rotation;
            }

            return Quaternion.LookRotation(
                direction.normalized,
                Vector3.up);
        }

        private Material CreateProjectileMaterial()
        {
            Shader shader =
                Shader.Find(""Universal Render Pipeline/Unlit"");

            if (shader == null)
            {
                shader =
                    Shader.Find(""Universal Render Pipeline/Lit"");
            }

            if (shader == null)
            {
                shader = Shader.Find(""Standard"");
            }

            if (shader == null)
            {
                return null;
            }

            Material material =
                new Material(shader);

            material.name =
                ""CannonProjectile_RuntimeMaterial"";

            if (material.HasProperty(""_BaseColor""))
            {
                material.SetColor(
                    ""_BaseColor"",
                    projectileColor);
            }

            if (material.HasProperty(""_Color""))
            {
                material.SetColor(
                    ""_Color"",
                    projectileColor);
            }

            material.color = projectileColor;

            return material;
        }

        private void SetTarget(Transform newTarget)
        {
            if (currentTarget == newTarget)
            {
                return;
            }

            if (logTargetChanges &&
                currentTarget != null)
            {
                Debug.Log(
                    ""[Siege Sketch] Cannon target lost."",
                    this);
            }

            currentTarget = newTarget;

            if (logTargetChanges &&
                currentTarget != null)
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
                    FindDeepChild(
                        child,
                        childName);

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

            // CannonDefense is overwritten IN PLACE to preserve its existing GUID.
            File.WriteAllText(
                Path.GetFullPath(CannonPath),
                cannonCode);

            // CannonProjectile is a new runtime component.
            File.WriteAllText(
                Path.GetFullPath(ProjectilePath),
                projectileCode);

            string cannonVerification =
                File.ReadAllText(Path.GetFullPath(CannonPath));

            string projectileVerification =
                File.ReadAllText(Path.GetFullPath(ProjectilePath));

            if (!cannonVerification.Contains("LaunchProjectile") ||
                !cannonVerification.Contains("Projectile") ||
                !projectileVerification.Contains("class CannonProjectile") ||
                !projectileVerification.Contains("TakeDamage"))
            {
                Debug.LogError(
                    "[Siege Sketch] Cannon projectile V6 verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                CannonPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.ImportAsset(
                ProjectilePath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] Cannon projectile V6 installed. " +
                "Damage now occurs on visible projectile impact. " +
                "CannonDefense GUID/references preserved.");
        }
    }
}
