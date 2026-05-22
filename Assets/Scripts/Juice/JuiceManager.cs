using UnityEngine;
using UnityEngine.Pool;
using System.Collections;
using Deserted.Core;
using Deserted.Combat;

namespace Deserted.Juice
{
    public class JuiceManager : MonoBehaviour
    {
        public static JuiceManager Instance { get; private set; }

        [Header("References")]
        [SerializeField] private CameraFollow cameraFollow;

        [Header("Damage Numbers")]
        [SerializeField] private GameObject damageNumberPrefab;
        [SerializeField] private int        damageNumberPoolSize = 24;

        private IObjectPool<DamageNumber> _dmgPool;
        private Coroutine                 _shakeRoutine;
        private Coroutine                 _hitStopRoutine;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;

            if (damageNumberPrefab != null)
            {
                _dmgPool = new ObjectPool<DamageNumber>(
                    createFunc:      ()  => Instantiate(damageNumberPrefab)
                                               .GetComponent<DamageNumber>(),
                    actionOnGet:     d   => d.gameObject.SetActive(true),
                    actionOnRelease: d   => d.gameObject.SetActive(false),
                    actionOnDestroy: d   => Destroy(d.gameObject),
                    collectionCheck: false,
                    defaultCapacity: damageNumberPoolSize
                );
            }
        }

        private void Start()
        {
            // Hook into every WeaponSystem in the scene (player may have multiple)
            foreach (var ws in FindObjectsOfType<WeaponSystem>())
            {
                ws.OnBulletHit   += HandleBulletHit;
                ws.OnWeaponFired += HandleWeaponFired;
            }

            // Hook into player's Health for game-over
            var playerGo = GameObject.FindGameObjectWithTag("Player");
            if (playerGo != null && playerGo.TryGetComponent<Health>(out var ph))
                ph.OnDied += () => GameManager.Instance?.TriggerGameOver();
        }

        // ── Called by WaveSpawner for each spawned zombie ─────────────────
        public void RegisterZombie(ZombieAI ai)
        {
            if (ai == null) return;
            ai.OnTookDamage += (dmg, pos) =>
            {
                SpawnDamageNumber(pos, dmg);
                FlashSprite(ai.GetComponent<SpriteRenderer>());
            };
        }

        // ── Bullet hit ────────────────────────────────────────────────────
        private void HandleBulletHit(WeaponData data, Vector2 pos)
        {
            TriggerHitStop(data.hitStopDuration);
            TriggerScreenShake(data.screenShakeIntensity, 0.12f);

            if (data.hapticOnHit)
                TriggerHaptic();
        }

        private void HandleWeaponFired(WeaponData data, Vector2 pos)
        {
            TriggerScreenShake(data.screenShakeIntensity * 0.3f, 0.06f);
        }

        // ── Hit Stop ──────────────────────────────────────────────────────
        public void TriggerHitStop(float duration)
        {
            if (duration <= 0f) return;
            if (_hitStopRoutine != null) StopCoroutine(_hitStopRoutine);
            _hitStopRoutine = StartCoroutine(HitStopRoutine(duration));
        }

        private IEnumerator HitStopRoutine(float duration)
        {
            Time.timeScale = 0.05f;
            yield return new WaitForSecondsRealtime(duration);
            Time.timeScale = 1f;
        }

        // ── Screen Shake ─────────────────────────────────────────────────
        public void TriggerScreenShake(float intensity, float duration)
        {
            if (intensity <= 0f || cameraFollow == null) return;
            if (_shakeRoutine != null) StopCoroutine(_shakeRoutine);
            _shakeRoutine = StartCoroutine(ShakeRoutine(intensity, duration));
        }

        private IEnumerator ShakeRoutine(float intensity, float duration)
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float dampen = 1f - elapsed / duration;
                cameraFollow.ShakeOffset =
                    (Vector3)(Random.insideUnitCircle * intensity * dampen);
                elapsed += Time.unscaledDeltaTime;
                yield return null;
            }
            cameraFollow.ShakeOffset = Vector3.zero;
        }

        // ── Sprite Flash ─────────────────────────────────────────────────
        public void FlashSprite(SpriteRenderer sr, float duration = 0.07f)
        {
            if (sr == null) return;
            StartCoroutine(FlashRoutine(sr, duration));
        }

        private IEnumerator FlashRoutine(SpriteRenderer sr, float duration)
        {
            if (sr == null) yield break;
            Color orig = sr.color;
            sr.color = Color.white;
            yield return new WaitForSecondsRealtime(duration);
            if (sr != null) sr.color = orig;
        }

        // ── Damage Numbers ────────────────────────────────────────────────
        public void SpawnDamageNumber(Vector3 worldPos, float damage)
        {
            if (_dmgPool == null) return;
            var dn = _dmgPool.Get();
            dn.Init(damage, worldPos, _dmgPool);
        }

        // ── Haptics ───────────────────────────────────────────────────────
        private static void TriggerHaptic()
        {
#if UNITY_ANDROID || UNITY_IOS
            Handheld.Vibrate();
#endif
        }
    }
}
