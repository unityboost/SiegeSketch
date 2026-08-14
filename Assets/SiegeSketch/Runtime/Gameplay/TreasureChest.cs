using SiegeSketch.Runtime.Core;
using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// Prototype 0 objective.
    ///
    /// The chest is reached when at least one living/active soldier enters
    /// the capture radius while the session is in Raid state.
    ///
    /// P0 uses a simple distance check rather than physics triggers so the
    /// graybox soldiers do not need colliders or rigidbodies.
    /// </summary>
    public sealed class TreasureChest : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private RaidSessionManager sessionManager;
        [SerializeField] private Transform squadRoot;

        [Header("Objective")]
        [SerializeField, Min(0.1f)] private float captureRadius = 0.85f;

        private bool reached;

        public bool Reached => reached;
        public float CaptureRadius => captureRadius;

        private void OnEnable()
        {
            if (sessionManager == null)
            {
                return;
            }

            sessionManager.RaidReset += HandleRaidReset;
        }

        private void OnDisable()
        {
            if (sessionManager == null)
            {
                return;
            }

            sessionManager.RaidReset -= HandleRaidReset;
        }

        private void Update()
        {
            if (reached ||
                sessionManager == null ||
                squadRoot == null ||
                sessionManager.CurrentState != RaidSessionManager.RaidState.Raid)
            {
                return;
            }

            for (int i = 0; i < squadRoot.childCount; i++)
            {
                Transform soldier = squadRoot.GetChild(i);

                if (!soldier.gameObject.activeInHierarchy)
                {
                    continue;
                }

                Vector3 delta = soldier.position - transform.position;
                delta.y = 0f;

                if (delta.sqrMagnitude <= captureRadius * captureRadius)
                {
                    ReachChest();
                    return;
                }
            }
        }

        private void ReachChest()
        {
            if (reached)
            {
                return;
            }

            reached = true;

            Debug.Log(
                "[Siege Sketch] Treasure chest reached -> VICTORY.",
                this);

            sessionManager.FinishRaid(true);
        }

        private void HandleRaidReset()
        {
            reached = false;
        }

#if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            Gizmos.DrawWireSphere(transform.position, captureRadius);
        }
#endif
    }
}
