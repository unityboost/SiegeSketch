using SiegeSketch.Runtime.Gameplay;
using UnityEngine;

namespace SiegeSketch.Runtime.Squad
{
    /// <summary>
    /// Prototype 0 wall combat coordinator.
    ///
    /// When SquadController is blocked by a DestructibleWall,
    /// only soldiers close enough to the wall are allowed to attack.
    /// Once the wall is destroyed, SquadController automatically resumes
    /// progression along the exact player-drawn route.
    /// </summary>
    [RequireComponent(typeof(SquadController))]
    public sealed class SquadWallCombat : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private SquadController squadController;

        [Header("Debug")]
        [SerializeField] private bool logAttacks;

        private SoldierAgent[] soldiers;

        private void Awake()
        {
            if (squadController == null)
            {
                squadController = GetComponent<SquadController>();
            }

            soldiers = GetComponentsInChildren<SoldierAgent>(true);
        }

        private void Update()
        {
            if (squadController == null || !squadController.IsBlocked)
            {
                return;
            }

            DestructibleWall wall = squadController.BlockingWall;

            if (wall == null || wall.IsDestroyed)
            {
                return;
            }

            Collider wallCollider = wall.GetComponent<Collider>();

            if (wallCollider == null)
            {
                Debug.LogError(
                    "[Siege Sketch] Blocking wall has no Collider.",
                    wall);

                return;
            }

            for (int i = 0; i < soldiers.Length; i++)
            {
                SoldierAgent soldier = soldiers[i];

                if (soldier == null ||
                    !soldier.gameObject.activeInHierarchy ||
                    !soldier.CanAttack())
                {
                    continue;
                }

                Vector3 closestPoint =
                    wallCollider.ClosestPoint(soldier.transform.position);

                Vector3 delta =
                    closestPoint - soldier.transform.position;

                delta.y = 0f;

                if (delta.sqrMagnitude >
                    soldier.AttackRange * soldier.AttackRange)
                {
                    continue;
                }

                soldier.CommitAttack();

                if (logAttacks)
                {
                    Debug.Log(
                        $"[Siege Sketch] {soldier.name} attacks wall for " +
                        $"{soldier.AttackDamage:0} damage.",
                        soldier);
                }

                bool destroyed =
                    wall.TakeDamage(soldier.AttackDamage);

                if (destroyed)
                {
                    return;
                }
            }
        }

        /// <summary>
        /// Recollects SoldierAgent components after graybox regeneration
        /// or future squad composition changes.
        /// </summary>
        public void RefreshSoldiers()
        {
            soldiers = GetComponentsInChildren<SoldierAgent>(true);

            for (int i = 0; i < soldiers.Length; i++)
            {
                soldiers[i]?.ResetCombat();
            }
        }
    }
}
