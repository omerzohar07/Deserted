// Deserted/Combat/ZombieAI.cs
// Chases the player, deals contact damage, reacts to hits, dies with flair.
// Pool-friendly: reset via Init() instead of Instantiate/Destroy.
// Separation keeps zombies from stacking — staggered per-zombie to save CPU.

using UnityEngine;
using System;
using Deserted.Core;

namespace Deserted.Combat
{
    [RequireComponent(typeof(Rigidbody2D))]
    [RequireComponent(typeof(Health))]
    public class ZombieAI : MonoBehaviour
    {
        // ─────────────────────────────────────────────
        //  Config
        // ─────────────────────────────────────────────
        [SerializeField] private EnemyData data;
        [SerializeField] private LayerMask  zombieLayer; // for separation — set to "Enemy" layer

        // ─────────────────────────────────────────────
        //  Juice Events
        // ─────────────────────────────────────────────
        public event Action<Vector2, EnemyData> OnDied;        // pos + data → loot, XP, death VFX
        public event Action<float, Vector2>     OnTookDamage;  // amount, pos → damage number, flash

        // ─────────────────────────────────────────────
        //  State
        // ─────────────────────────────────────────────
        private enum State { Chase, Dead }
        private State _state;

        // ─────────────────────────────────────────────
        //  Components
        // ─────────────────────────────────────────────
        private Rigidbody2D _rb;
        private Health      _health;
        private AudioSource _audio;
        private SpriteRenderer _sprite;

        // ─────────────────────────────────────────────
        //  Runtime
        // ─────────────────────────────────────────────
        private Transform _player;
        private float     _attackTimer;
        private int       _frameOffset;      // staggers separation calc across zombies
        private Vector2   _cachedSeparation; // reused between recalcs to avoid jitter

        // Shared across all instances — safe in single-threaded Unity, zero GC
        private static readonly Collider2D[] _separationBuffer = new Collider2D[8];

        // ─────────────────────────────────────────────
        //  Init
        // ─────────────────────────────────────────────
        private void Awake()
        {
            _rb     = GetComponent<Rigidbody2D>();
            _health = GetComponent<Health>();
            _audio  = gameObject.AddComponent<AudioSource>();
            _sprite = GetComponent<SpriteRenderer>();

            _audio.playOnAwake  = false;
            _audio.spatialBlend = 0f;

            ConfigureRigidbody();
        }

        private void Start()
        {
            CachePlayer();
            SubscribeToHealth();
            _frameOffset = UnityEngine.Random.Range(0, 4); // stagger frame bucket
        }

        /// <summary>
        /// Called by WaveSpawner when pulling from pool.
        /// Resets all state so the zombie is fresh.
        /// </summary>
        public void Init(EnemyData enemyData)
        {
            // Clear subscribers so pooled reuse doesn't accumulate duplicate handlers
            OnDied       = null;
            OnTookDamage = null;

            data   = enemyData;
            _state = State.Chase;
            _attackTimer      = 0f;
            _cachedSeparation = Vector2.zero;

            _health.Init(data.maxHealth);

            if (_rb != null)
                _rb.velocity = Vector2.zero;
        }

        private void ConfigureRigidbody()
        {
            _rb.gravityScale           = 0f;
            _rb.freezeRotation         = true;
            _rb.drag                   = 3f;  // slight drag prevents sliding through player on death
            _rb.angularDrag            = 0f;
            _rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        }

        private void CachePlayer()
        {
            var playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null) _player = playerObj.transform;
        }

        private void SubscribeToHealth()
        {
            _health.OnDamaged += HandleDamaged;
            _health.OnDied    += HandleDied;
        }

        private void OnDestroy()
        {
            if (_health == null) return;
            _health.OnDamaged -= HandleDamaged;
            _health.OnDied    -= HandleDied;
        }

        // ─────────────────────────────────────────────
        //  Loop
        // ─────────────────────────────────────────────
        private void Update()
        {
            if (_state == State.Dead || data == null || _player == null) return;

            if (_attackTimer > 0f)
            {
                _attackTimer -= Time.deltaTime;
                return;
            }

            float distSq = ((Vector2)(_player.position - transform.position)).sqrMagnitude;
            if (distSq > data.attackRange * data.attackRange) return;

            if (_player.TryGetComponent<Health>(out var health))
            {
                health.TakeDamage(data.contactDamage);
                _attackTimer = data.attackCooldown;
            }
        }

        private void FixedUpdate()
        {
            if (_state == State.Dead || _player == null || data == null) return;

            // Recalculate separation every 4 physics frames, staggered per zombie
            if ((Time.frameCount + _frameOffset) % 4 == 0)
                _cachedSeparation = CalculateSeparation();

            ChasePlayer();
        }

        // ─────────────────────────────────────────────
        //  Movement
        // ─────────────────────────────────────────────
        private void ChasePlayer()
        {
            Vector2 toPlayer = ((Vector2)_player.position - (Vector2)transform.position).normalized;

            // Blend chase direction with separation to keep zombies spread out
            Vector2 moveDir = (toPlayer + _cachedSeparation * 1.2f).normalized;
            _rb.velocity = moveDir * data.moveSpeed;

            // Flip sprite to face movement direction
            if (_sprite != null)
                _sprite.flipX = moveDir.x < 0f;
        }

        private Vector2 CalculateSeparation()
        {
            int count = Physics2D.OverlapCircleNonAlloc(
                transform.position, data.separationRadius, _separationBuffer, zombieLayer);

            Vector2 push = Vector2.zero;
            int     hits = 0;

            for (int i = 0; i < count; i++)
            {
                if (_separationBuffer[i].gameObject == gameObject) continue;

                Vector2 away = (Vector2)transform.position
                             - (Vector2)_separationBuffer[i].transform.position;

                // Weight by proximity — closer = harder push
                float dist = away.magnitude;
                if (dist > 0.001f)
                    push += away / (dist * dist);

                hits++;
            }

            return hits > 0 ? push.normalized : Vector2.zero;
        }


        // ─────────────────────────────────────────────
        //  Damage Response
        // ─────────────────────────────────────────────
        private void HandleDamaged(float amount, float currentHp)
        {
            OnTookDamage?.Invoke(amount, transform.position); // JuiceManager: damage number, flash

            PlaySound(data.hitSound);
        }

        private void HandleDied()
        {
            if (_state == State.Dead) return; // guard double-fire

            _state       = State.Dead;
            _rb.velocity = Vector2.zero;

            PlaySound(data.deathSound);
            OnDied?.Invoke(transform.position, data); // WaveSpawner + LootSystem + JuiceManager

            // Pooled objects deactivate here — WaveSpawner returns them to pool on OnDied
            gameObject.SetActive(false);
        }

        // ─────────────────────────────────────────────
        //  Public API
        // ─────────────────────────────────────────────

        /// <summary>
        /// Called by Bullet on hit. Resistance from EnemyData scales the force.
        /// </summary>
        public void ApplyKnockback(Vector2 force)
        {
            if (_state == State.Dead) return;
            float scale = 1f - Mathf.Clamp01(data.knockbackResistance);
            _rb.AddForce(force * scale, ForceMode2D.Impulse);
        }

        // ─────────────────────────────────────────────
        //  Audio
        // ─────────────────────────────────────────────
        private void PlaySound(AudioClip clip)
        {
            if (clip == null || data == null) return;
            _audio.pitch = UnityEngine.Random.Range(0.88f, 1.12f);
            _audio.PlayOneShot(clip, data.volume);
        }

        // ─────────────────────────────────────────────
        //  Editor
        // ─────────────────────────────────────────────
        private void OnDrawGizmosSelected()
        {
            if (data == null) return;

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, data.attackRange);

            Gizmos.color = new Color(1f, 0.5f, 0f, 0.25f);
            Gizmos.DrawWireSphere(transform.position, data.separationRadius);
        }
    }
}
