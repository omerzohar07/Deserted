// Deserted/Combat/EnemyData.cs
// ScriptableObject — all zombie tuning lives here.
// Right-click in Project → Create → Deserted → Enemy Data

using UnityEngine;

namespace Deserted.Combat
{
    [CreateAssetMenu(fileName = "New EnemyData", menuName = "Deserted/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        [Header("Identity")]
        public string enemyName = "Desert Zombie";

        [Header("Stats")]
        public float maxHealth      = 30f;
        public float moveSpeed      = 2.5f;
        public float contactDamage  = 10f;
        public float attackCooldown = 0.8f;   // seconds between contact damage ticks
        public float attackRange    = 0.7f;   // melee reach in world units

        [Header("Physics")]
        public float separationRadius = 0.7f; // how far zombies push each other apart
        [Range(0f, 1f)]
        public float knockbackResistance = 0.3f; // 0 = full knockback, 1 = immune

        [Header("Rewards")]
        public int gemValue  = 1;
        public int xpValue   = 5;
        public int goldValue = 0;

        [Header("Audio")]
        public AudioClip hitSound;
        public AudioClip deathSound;
        [Range(0f, 1f)]
        public float volume = 0.7f;
    }
}
