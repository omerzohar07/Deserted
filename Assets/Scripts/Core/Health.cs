// Deserted/Core/Health.cs
// Minimal stub — full implementation (death FX, loot drop, events) comes next session.
// Bullet.cs depends on this to compile.

using UnityEngine;
using System;

namespace Deserted.Core
{
    public class Health : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;

        public float Current      { get; private set; }
        public float Max          => maxHealth;
        public bool  IsDead       { get; private set; }
        public bool  IsInvincible { get; set; }

        // Juice Events
        public event Action<float, float> OnDamaged;   // (damage, currentHp)
        public event Action               OnDied;

        private void Awake() => Current = maxHealth;

        /// <summary>Called by ZombieAI/WaveSpawner to override Inspector value at runtime.</summary>
        public void Init(float hp)
        {
            maxHealth = hp;
            Current   = hp;
            IsDead    = false;
        }

        public void TakeDamage(float amount)
        {
            if (IsDead || IsInvincible || amount <= 0f) return;

            Current = Mathf.Max(0f, Current - amount);
            OnDamaged?.Invoke(amount, Current);

            if (Current <= 0f)
            {
                IsDead = true;
                OnDied?.Invoke();
            }
        }

        public void Heal(float amount)
        {
            if (IsDead) return;
            Current = Mathf.Min(maxHealth, Current + amount);
        }

        public void AddMaxHealth(float amount)
        {
            maxHealth += amount;
            Current   += amount; // also top up by the same amount
        }
    }
}
