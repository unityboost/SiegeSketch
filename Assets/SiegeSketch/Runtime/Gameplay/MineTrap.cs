using System.Collections;
using SiegeSketch.Runtime.Core;
using SiegeSketch.Runtime.Squad;
using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    public sealed class MineTrap : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform squadRoot;
        [SerializeField] private RaidSessionManager sessionManager;
        [SerializeField] private Transform visualRoot;

        [Header("Trigger")]
        [SerializeField, Min(0.1f)] private float triggerRadius = 0.72f;
        [SerializeField, Min(0f)] private float fuseDelay = 0.22f;

        [Header("Explosion")]
        [SerializeField, Min(0.1f)] private float explosionRadius = 1.20f;
        [SerializeField, Min(0f)] private float damage = 70f;
        [SerializeField, Min(0.03f)] private float flashLifetime = 0.16f;
        [SerializeField] private Color flashColor =
            new Color(1f, 0.34f, 0.05f, 1f);

        [Header("Debug")]
        [SerializeField] private bool logEvents = true;

        private bool triggered;
        private bool consumed;
        private Vector3 initialScale;

        public bool IsTriggered => triggered;
        public bool IsConsumed => consumed;

        private void Awake()
        {
            if (visualRoot == null)
            {
                visualRoot = transform;
            }

            initialScale = visualRoot.localScale;
        }

        private void Update()
        {
            if (triggered || consumed)
            {
                return;
            }

            if (sessionManager == null ||
                sessionManager.CurrentState != RaidSessionManager.RaidState.Raid)
            {
                return;
            }

            SoldierAgent enteringSoldier =
                FindFirstSoldierInside(triggerRadius);

            if (enteringSoldier != null)
            {
                triggered = true;

                if (logEvents)
                {
                    Debug.Log(
                        "[Siege Sketch] Mine triggered by " +
                        enteringSoldier.name + ".",
                        this);
                }

                StartCoroutine(FuseRoutine());
            }
        }

        private IEnumerator FuseRoutine()
        {
            float elapsed = 0f;

            while (elapsed < fuseDelay)
            {
                elapsed += Time.deltaTime;

                if (visualRoot != null)
                {
                    float pulse =
                        1f + Mathf.Sin(elapsed * 45f) * 0.08f;

                    visualRoot.localScale =
                        initialScale * pulse;
                }

                yield return null;
            }

            if (visualRoot != null)
            {
                visualRoot.localScale = initialScale;
            }

            Detonate();
        }

        private void Detonate()
        {
            if (consumed)
            {
                return;
            }

            consumed = true;
            int hitCount = 0;

            if (squadRoot != null)
            {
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

                    if (HorizontalDistance(
                            transform.position,
                            agent.transform.position) <= explosionRadius)
                    {
                        agent.TakeDamage(damage);
                        hitCount++;
                    }
                }
            }

            SpawnExplosionFlash();

            if (logEvents)
            {
                Debug.Log(
                    "[Siege Sketch] Mine detonated for " +
                    damage +
                    " AoE damage. Soldiers hit: " +
                    hitCount + ".",
                    this);
            }

            if (visualRoot != null &&
                visualRoot != transform)
            {
                visualRoot.gameObject.SetActive(false);
            }
        }

        public void ResetTrap()
        {
            StopAllCoroutines();

            triggered = false;
            consumed = false;

            if (visualRoot != null)
            {
                visualRoot.localScale = initialScale;
                visualRoot.gameObject.SetActive(true);
            }
        }

        private SoldierAgent FindFirstSoldierInside(float radius)
        {
            if (squadRoot == null)
            {
                return null;
            }

            SoldierAgent[] agents =
                squadRoot.GetComponentsInChildren<SoldierAgent>(true);

            float sqrRadius = radius * radius;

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

                if (delta.sqrMagnitude <= sqrRadius)
                {
                    return agent;
                }
            }

            return null;
        }

        private void SpawnExplosionFlash()
        {
            GameObject flash =
                GameObject.CreatePrimitive(PrimitiveType.Sphere);

            flash.name = "MineExplosionFlash";
            flash.transform.position =
                transform.position + Vector3.up * 0.30f;

            flash.transform.localScale =
                Vector3.one * explosionRadius * 1.35f;

            Collider collider =
                flash.GetComponent<Collider>();

            if (collider != null)
            {
                Destroy(collider);
            }

            Renderer renderer =
                flash.GetComponent<Renderer>();

            Shader shader =
                Shader.Find("Universal Render Pipeline/Unlit");

            if (shader == null)
            {
                shader = Shader.Find("Universal Render Pipeline/Lit");
            }

            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            if (renderer != null && shader != null)
            {
                Material material = new Material(shader);
                material.name = "MineExplosion_RuntimeMaterial";

                if (material.HasProperty("_BaseColor"))
                {
                    material.SetColor("_BaseColor", flashColor);
                }

                if (material.HasProperty("_Color"))
                {
                    material.SetColor("_Color", flashColor);
                }

                material.color = flashColor;
                renderer.material = material;
            }

            Destroy(flash, flashLifetime);
        }

        private static float HorizontalDistance(
            Vector3 a,
            Vector3 b)
        {
            Vector3 delta = b - a;
            delta.y = 0f;
            return delta.magnitude;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(
                transform.position,
                triggerRadius);

            Gizmos.DrawWireSphere(
                transform.position,
                explosionRadius);
        }
#endif
    }
}
