using System.IO;
using UnityEditor;
using UnityEngine;

namespace SiegeSketch.Editor
{
    public static class SiegeSketchPatchProjectileWallBlockingV61
    {
        private const string TargetPath =
            "Assets/SiegeSketch/Runtime/Gameplay/CannonProjectile.cs";

        [MenuItem("Siege Sketch/Repair/017 - Projectile Wall Blocking V6.1")]
        public static void Patch()
        {
            if (!File.Exists(TargetPath))
            {
                Debug.LogError(
                    "[Siege Sketch] CannonProjectile.cs not found at: " +
                    TargetPath);
                return;
            }

            string code = @"using SiegeSketch.Runtime.Squad;
using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// P0 cannon projectile V6.1.
    ///
    /// Visible homing projectile with swept wall blocking:
    /// - damage is applied only when the projectile reaches its soldier target
    /// - intact DestructibleWall colliders absorb the shot
    /// - walls are not damaged by their own cannon
    /// - SphereCast prevents fast projectiles from tunnelling through walls
    /// </summary>
    public sealed class CannonProjectile : MonoBehaviour
    {
        private Transform target;
        private SoldierAgent targetAgent;

        private float damage;
        private float speed;
        private float hitRadius;
        private float impactDuration;

        private Vector3 lastTargetPosition;
        private bool impacted;
        private float impactTimer;
        private Vector3 flightScale;

        // Small reusable buffer: no per-frame SphereCastAll allocation.
        private readonly RaycastHit[] wallHitBuffer = new RaycastHit[12];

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
                    ? target.GetComponent<SoldierAgent>()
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

            if (distance <= hitRadius)
            {
                transform.position = lastTargetPosition;
                BeginImpact(applyTargetDamage: true);
                return;
            }

            if (distance <= 0.0001f)
            {
                BeginImpact(applyTargetDamage: true);
                return;
            }

            Vector3 direction = toTarget / distance;
            float travelDistance =
                Mathf.Min(speed * Time.deltaTime, distance);

            if (TryHitBlockingWall(
                    direction,
                    travelDistance,
                    out RaycastHit wallHit))
            {
                // Stop exactly on the wall surface.
                transform.position =
                    wallHit.point -
                    direction * Mathf.Min(hitRadius * 0.20f, 0.025f);

                BeginImpact(applyTargetDamage: false);
                return;
            }

            transform.position += direction * travelDistance;
            transform.rotation =
                Quaternion.LookRotation(direction, Vector3.up);

            // If this frame reaches the target, resolve the soldier impact now.
            if (travelDistance >= distance - 0.0001f)
            {
                transform.position = lastTargetPosition;
                BeginImpact(applyTargetDamage: true);
            }
        }

        private bool TryHitBlockingWall(
            Vector3 direction,
            float travelDistance,
            out RaycastHit nearestWallHit)
        {
            nearestWallHit = default;

            if (travelDistance <= 0f)
            {
                return false;
            }

            int hitCount =
                Physics.SphereCastNonAlloc(
                    transform.position,
                    hitRadius,
                    direction,
                    wallHitBuffer,
                    travelDistance,
                    ~0,
                    QueryTriggerInteraction.Ignore);

            bool foundWall = false;
            float nearestDistance = float.PositiveInfinity;

            for (int i = 0; i < hitCount; i++)
            {
                RaycastHit hit = wallHitBuffer[i];

                if (hit.collider == null)
                {
                    continue;
                }

                DestructibleWall wall =
                    hit.collider.GetComponentInParent<DestructibleWall>();

                if (wall == null || wall.IsDestroyed)
                {
                    continue;
                }

                if (hit.distance < nearestDistance)
                {
                    nearestDistance = hit.distance;
                    nearestWallHit = hit;
                    foundWall = true;
                }
            }

            return foundWall;
        }

        private void BeginImpact(bool applyTargetDamage)
        {
            if (impacted)
            {
                return;
            }

            impacted = true;
            impactTimer = 0f;

            if (applyTargetDamage &&
                targetAgent != null &&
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
            return targetTransform.position + Vector3.up * 0.35f;
        }
    }
}
";
            string fullPath = Path.GetFullPath(TargetPath);

            File.WriteAllText(fullPath, code);

            string verification = File.ReadAllText(fullPath);

            if (!verification.Contains("SphereCastNonAlloc") ||
                !verification.Contains("DestructibleWall") ||
                !verification.Contains("applyTargetDamage: false"))
            {
                Debug.LogError(
                    "[Siege Sketch] Projectile wall blocking V6.1 verification failed.");
                return;
            }

            AssetDatabase.ImportAsset(
                TargetPath,
                ImportAssetOptions.ForceUpdate);

            AssetDatabase.Refresh(
                ImportAssetOptions.ForceUpdate);

            Debug.Log(
                "[Siege Sketch] Projectile wall blocking V6.1 installed. " +
                "Intact walls now absorb cannon shots without damaging soldiers. " +
                "Existing CannonProjectile GUID preserved.");
        }
    }
}
