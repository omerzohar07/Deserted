using UnityEngine;
using UnityEngine.Pool;
using System.Collections;
using System;
using Deserted.Core;
using Deserted.Juice;

namespace Deserted.Combat
{
    public class WaveSpawner : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GameObject zombiePrefab;
        [SerializeField] private EnemyData  baseEnemyData;
        [SerializeField] private GameObject healthPickupPrefab;

        [Header("Health Drop")]
        [SerializeField, Range(0f, 1f)] private float healthDropChance = 0.30f;

        [Header("Wave Config")]
        [SerializeField] private float spawnRadius        = 12f;
        [SerializeField] private float timeBetweenWaves   = 3f;
        [SerializeField] private int   baseZombieCount    = 5;
        [SerializeField] private float speedScalePerWave  = 0.08f;
        [SerializeField] private float damageScalePerWave = 2f;   // extra contact dmg per wave

        [Header("Pool")]
        [SerializeField] private int poolSize = 60;

        public event Action<ZombieAI> OnZombieSpawned;

        private IObjectPool<ZombieAI> _pool;
        private Transform             _player;
        private int                   _aliveCount;
        private int                   _currentWave;
        private bool                  _spawning;

        private void Start()
        {
            var playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo != null) _player = playerGo.transform;

            _pool = new ObjectPool<ZombieAI>(
                createFunc:      CreateZombie,
                actionOnGet:     z => z.gameObject.SetActive(true),
                actionOnRelease: z => z.gameObject.SetActive(false),
                actionOnDestroy: z => Destroy(z.gameObject),
                collectionCheck: false,
                defaultCapacity: poolSize,
                maxSize:         poolSize
            );

            StartCoroutine(RunWaves());
        }

        private ZombieAI CreateZombie()
        {
            var go = Instantiate(zombiePrefab);
            go.SetActive(false);
            return go.GetComponent<ZombieAI>();
        }

        private IEnumerator RunWaves()
        {
            while (true)
            {
                if (GameManager.Instance?.State == GameManager.GameState.GameOver)
                    yield break;

                _currentWave++;
                _aliveCount = 0;
                GameManager.Instance?.SetWave(_currentWave);

                yield return StartCoroutine(SpawnWave(_currentWave));

                // Wait at least one frame so _aliveCount is populated before checking
                yield return null;
                yield return new WaitUntil(() => _aliveCount <= 0);

                yield return new WaitForSeconds(timeBetweenWaves);
            }
        }

        private IEnumerator SpawnWave(int wave)
        {
            int count = baseZombieCount + (wave - 1) * 3;

            for (int i = 0; i < count; i++)
            {
                if (GameManager.Instance?.State == GameManager.GameState.GameOver)
                    yield break;

                SpawnOne(wave);
                yield return new WaitForSeconds(0.25f);
            }
        }

        private void SpawnOne(int wave)
        {
            if (_player == null) return;

            ZombieAI zombie = _pool.Get();

            // Spawn at random point outside camera view
            Vector2 offset  = UnityEngine.Random.insideUnitCircle.normalized * spawnRadius;
            zombie.transform.position = (Vector2)_player.position + offset;

            // Scale stats per wave
            var scaledData = ScriptableObject.CreateInstance<EnemyData>();
            scaledData.maxHealth           = baseEnemyData.maxHealth;
            scaledData.moveSpeed           = baseEnemyData.moveSpeed    + wave * speedScalePerWave;
            scaledData.contactDamage       = baseEnemyData.contactDamage + wave * damageScalePerWave;
            scaledData.attackCooldown      = baseEnemyData.attackCooldown;
            scaledData.attackRange         = baseEnemyData.attackRange;
            scaledData.separationRadius    = baseEnemyData.separationRadius;
            scaledData.knockbackResistance = baseEnemyData.knockbackResistance;
            scaledData.gemValue            = baseEnemyData.gemValue;
            scaledData.xpValue             = baseEnemyData.xpValue;
            scaledData.volume              = baseEnemyData.volume;

            zombie.Init(scaledData);

            _aliveCount++;

            // Wire death callback
            zombie.OnDied += (pos, data) => HandleZombieDied(zombie, pos, data);

            // Notify JuiceManager so it can hook SpriteFlash + damage numbers
            JuiceManager.Instance?.RegisterZombie(zombie);
            OnZombieSpawned?.Invoke(zombie);
        }

        private void HandleZombieDied(ZombieAI zombie, Vector2 pos, EnemyData data)
        {
            _aliveCount = Mathf.Max(0, _aliveCount - 1);
            GameManager.Instance?.AddScore(10 + _currentWave * 5);
            GameManager.Instance?.AddGems(data.gemValue);

            XpSystem.Instance?.AddXp(data.xpValue);

            if (healthPickupPrefab != null && UnityEngine.Random.value < healthDropChance)
                Instantiate(healthPickupPrefab, pos, Quaternion.identity);

            // Return to pool after a tiny delay so SetActive(false) in ZombieAI runs first
            StartCoroutine(ReleaseNextFrame(zombie));
        }

        private IEnumerator ReleaseNextFrame(ZombieAI zombie)
        {
            yield return null;
            _pool.Release(zombie);
        }
    }
}
