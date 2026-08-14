using UnityEngine;

namespace SiegeSketch.Runtime.Squad
{
    /// <summary>
    /// Prototype 0 soldier combat data.
    ///
    /// Movement remains controlled by SquadController.
    /// This component only owns the soldier's basic combat values
    /// and attack timing for short-range obstacle attacks.
    /// </summary>
    public sealed class SoldierAgent : MonoBehaviour
    {
        [Header("Combat")]
        [SerializeField, Min(0.1f)] private float attackDamage = 20f;
        [SerializeField, Min(0.05f)] private float attackInterval = 0.5f;
        [SerializeField, Min(0.05f)] private float attackRange = 0.65f;

        private float nextAttackTime;

        public float AttackDamage => attackDamage;
        public float AttackInterval => attackInterval;
        public float AttackRange => attackRange;

        /// <summary>
        /// Returns true when this soldier is ready to attack again.
        /// </summary>
        public bool CanAttack()
        {
            return Time.time >= nextAttackTime;
        }

        /// <summary>
        /// Consumes the soldier's attack cooldown.
        /// The actual target damage is applied by the system coordinating combat.
        /// </summary>
        public void CommitAttack()
        {
            nextAttackTime = Time.time + attackInterval;
        }

        /// <summary>
        /// Resets the attack timer for a fresh raid.
        /// </summary>
        public void ResetCombat()
        {
            nextAttackTime = 0f;
        }
    }
}
