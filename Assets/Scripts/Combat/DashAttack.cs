// Damages and scatters enemies the player passes through while dashing.
// Player is invincible for the duration of the dash.
// dashDamage is public so GunShop can upgrade it.
using UnityEngine;
using System.Collections.Generic;
using Deserted.Core;

namespace Deserted.Combat
{
    [RequireComponent(typeof(PlayerMotor))]
    public class DashAttack : MonoBehaviour
    {
        [SerializeField] public  float     dashDamage  = 25f;
        [SerializeField] private float     hitRadius   = 0.8f;
        [SerializeField] private float     knockbackForce = 14f;
        [SerializeField] private LayerMask enemyLayer;

        private PlayerMotor _motor;
        private Health      _playerHealth;
        private bool        _wasDashing;
        private readonly HashSet<int> _hitThisDash = new HashSet<int>();

        private static readonly Collider2D[] _buffer = new Collider2D[16];

        private void Awake()
        {
            _motor        = GetComponent<PlayerMotor>();
            _playerHealth = GetComponent<Health>();
        }

        private void FixedUpdate()
        {
            bool dashing = _motor.IsDashing;

            if (!_wasDashing && dashing)
            {
                _hitThisDash.Clear();
                if (_playerHealth != null) _playerHealth.IsInvincible = true;
            }

            if (dashing)
                HitNearby();

            if (_wasDashing && !dashing)
                if (_playerHealth != null) _playerHealth.IsInvincible = false;

            _wasDashing = dashing;
        }

        private void HitNearby()
        {
            int count = Physics2D.OverlapCircleNonAlloc(
                transform.position, hitRadius, _buffer, enemyLayer);

            // Perpendicular to dash direction — used to push zombies to the sides
            Vector2 lateral = Vector2.Perpendicular(_motor.DashDirection);

            for (int i = 0; i < count; i++)
            {
                var col = _buffer[i];
                int id  = col.GetInstanceID();
                if (_hitThisDash.Contains(id)) continue;
                _hitThisDash.Add(id);

                if (col.TryGetComponent<Health>(out var hp))
                    hp.TakeDamage(dashDamage);

                if (col.TryGetComponent<ZombieAI>(out var ai))
                {
                    Vector2 toZombie = (Vector2)col.transform.position - (Vector2)transform.position;
                    // Determine which side of the dash path this zombie is on
                    float side       = Mathf.Sign(Vector2.Dot(toZombie, lateral));
                    // Blend: away from player center + strong lateral push to that side
                    Vector2 knockDir = (toZombie.normalized + lateral * side * 2f).normalized;
                    ai.ApplyKnockback(knockDir * knockbackForce);
                }
            }
        }
    }
}
