using System;
using UnityEngine;

namespace SiegeSketch.Runtime.Gameplay
{
    /// <summary>
    /// Prototype 0 destructible wall.
    ///
    /// This component only owns the wall health/destruction state.
    /// Squad blocking and soldier attacks are connected in the next steps.
    /// </summary>
    public sealed class DestructibleWall : MonoBehaviour
    {
        [Header("Health")]
        [SerializeField, Min(1f)] private float maxHealth = 250f;
        [SerializeField] private float currentHealth;

        [Header("Destruction")]
        [SerializeField] private bool disableObjectWhenDestroyed = true;

        public float MaxHealth => maxHealth;
        public float CurrentHealth => currentHealth;
        public float HealthNormalized =>
            maxHealth > 0f ? Mathf.Clamp01(currentHealth / maxHealth) : 0f;

        public bool IsDestroyed { get; private set; }

        public event Action<DestructibleWall, float> Damaged;
        public event Action<DestructibleWall> Destroyed;

        private void Awake()
        {
            RestoreFullHealth();
        }

        /// <summary>
        /// Applies positive damage to the wall.
        /// Returns true when the wall is destroyed by this hit.
        /// </summary>
        public bool TakeDamage(float damage)
        {
            if (IsDestroyed || damage <= 0f)
            {
                return false;
            }

            float previousHealth = currentHealth;

            currentHealth = Mathf.Max(
                0f,
                currentHealth - damage);

            float appliedDamage =
                previousHealth - currentHealth;

            if (appliedDamage > 0f)
            {
                Damaged?.Invoke(this, appliedDamage);

                Debug.Log(
                    $"[Siege Sketch] Wall hit: {currentHealth:0}/{maxHealth:0} HP",
                    this);
            }

            if (currentHealth > 0f)
            {
                return false;
            }

            DestroyWall();
            return true;
        }

        /// <summary>
        /// Restores the wall to its initial Prototype 0 state.
        /// </summary>
        public void RestoreFullHealth()
        {
            IsDestroyed = false;
            currentHealth = maxHealth;

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }

        private void DestroyWall()
        {
            if (IsDestroyed)
            {
                return;
            }

            IsDestroyed = true;

            Debug.Log(
                "[Siege Sketch] Wall destroyed.",
                this);

            Destroyed?.Invoke(this);

            if (disableObjectWhenDestroyed)
            {
                gameObject.SetActive(false);
            }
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
