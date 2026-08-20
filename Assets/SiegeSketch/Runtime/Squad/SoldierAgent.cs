using System;
using UnityEngine;

namespace SiegeSketch.Runtime.Squad
{
    public sealed class SoldierAgent : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField] private float currentHealth;

        [Header("Combat")]
        [SerializeField, Min(0.1f)] private float attackDamage = 20f;
        [SerializeField, Min(0.05f)] private float attackInterval = 0.5f;
        [SerializeField, Min(0.05f)] private float attackRange = 0.65f;

        private float nextAttackTime;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float HealthNormalized =>
            maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

        public bool IsDead { get; private set; }

        public float AttackDamage => attackDamage;
        public float AttackInterval => attackInterval;
        public float AttackRange => attackRange;

        public event Action<SoldierAgent, float> Damaged;
        public event Action<SoldierAgent> Died;

        private void Awake()
        {
            ResetCombat();
        }

        public bool TakeDamage(float damage)
        {
            if (IsDead || damage <= 0f)
            {
                return false;
            }

            float previousHealth = currentHealth;
            currentHealth = Mathf.Max(0f, currentHealth - damage);

            float appliedDamage = previousHealth - currentHealth;

            if (appliedDamage > 0f)
            {
                Damaged?.Invoke(this, appliedDamage);

                Debug.Log(
                    $"[Siege Sketch] {name} hit: {currentHealth:0}/{maxHealth:0} HP",
                    this);
            }

            if (currentHealth > 0f)
            {
                return false;
            }

            Die();
            return true;
        }

        public bool CanAttack()
        {
            return !IsDead && Time.time >= nextAttackTime;
        }

        public void CommitAttack()
        {
            if (IsDead)
            {
                return;
            }

            nextAttackTime = Time.time + attackInterval;
        }

        public void ResetCombat()
        {
            IsDead = false;
            currentHealth = maxHealth;
            nextAttackTime = 0f;

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }

        private void Die()
        {
            if (IsDead)
            {
                return;
            }

            IsDead = true;
            currentHealth = 0f;

            Debug.Log(
                $"[Siege Sketch] {name} died.",
                this);

            Died?.Invoke(this);
            gameObject.SetActive(false);
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            maxHealth = Mathf.Max(1f, maxHealth);

            if (!Application.isPlaying)
            {
                currentHealth = maxHealth;
            }
        }
#endif
    }
}
