// Deserted/Combat/Bullet.cs
// Pooled projectile. Moves in a direction, detects hits, returns to pool.
// Never Instantiate/Destroy — always retrieved and released via ObjectPool.

using UnityEngine;
using UnityEngine.Pool;
using System;
using Deserted.Core;

namespace Deserted.Combat
{
    [RequireComponent(typeof(Collider2D))]
    public class Bullet : MonoBehaviour
    {
        // ─────────────────────────────────────────────
        //  Juice Events — WeaponSystem wires these to JuiceManager
        // ─────────────────────────────────────────────
        public event Action<Vector2, WeaponData> OnHitEnemy;  // pos + weapon stats for scaled juice
        public event Action<Vector2>             OnHitWall;
        public event Action<Vector2>             OnExpired;   // fizzled out at max range

        // ─────────────────────────────────────────────
        //  Private
        // ─────────────────────────────────────────────
        private WeaponData          _data;
        private Vector2             _direction;
        private float               _distanceTravelled;
        private int                 _pierceRemaining;
        private IObjectPool<Bullet> _pool;

        // ─────────────────────────────────────────────
        //  Init — called by WeaponSystem on pool.Get()
        // ─────────────────────────────────────────────
        public void Init(WeaponData data, Vector2 direction, IObjectPool<Bullet> pool)
        {
            _data              = data;
            _direction         = direction;
            _pool              = pool;
            _distanceTravelled = 0f;
            _pierceRemaining   = data.pierceCount;
        }

        // ─────────────────────────────────────────────
        //  Loop
        // ─────────────────────────────────────────────
        private void Update()
        {
            float step = _data.bulletSpeed * Time.deltaTime;
            transform.Translate(_direction * step, Space.World);
            _distanceTravelled += step;

            if (_distanceTravelled >= _data.detectionRange)
            {
                OnExpired?.Invoke(transform.position);
                Release();
            }
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            bool isEnemy = other.gameObject.layer == LayerMask.NameToLayer("Enemy");

            if (isEnemy && other.TryGetComponent<Health>(out var health))
            {
                health.TakeDamage(_data.damage);
                OnHitEnemy?.Invoke(transform.position, _data);

                if (_pierceRemaining <= 0)
                    Release();
                else
                    _pierceRemaining--;
            }
            else if (!isEnemy && !other.isTrigger && !other.CompareTag("Player"))
            {
                OnHitWall?.Invoke(transform.position);
                Release();
            }
        }

        // ─────────────────────────────────────────────
        //  Pool
        // ─────────────────────────────────────────────
        private void Release()
        {
            _pool?.Release(this);
        }
    }
}
