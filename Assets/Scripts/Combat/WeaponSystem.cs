// Deserted/Combat/WeaponSystem.cs
// Auto-aims at nearest enemy and fires all equipped weapons independently.
// Uses Unity ObjectPool — zero Instantiate calls at runtime after warmup.
// Add weapons at runtime via AddWeapon() for the upgrade/loot system.

using UnityEngine;
using UnityEngine.Pool;
using System;
using System.Collections.Generic;
using Deserted.Core;

namespace Deserted.Combat
{
    public class WeaponSystem : MonoBehaviour
    {
        // ─────────────────────────────────────────────
        //  Config
        // ─────────────────────────────────────────────
        [Header("Loadout — drag WeaponData assets here")]
        [SerializeField] private List<WeaponData> equippedWeapons = new();

        [Header("Targeting")]
        [SerializeField] private LayerMask enemyLayer;

        [Header("Muzzle")]
        [SerializeField] private Transform muzzlePoint; // assign child transform; falls back to self

        [Header("Pool Settings")]
        [SerializeField] private int poolDefaultCapacity = 20;
        [SerializeField] private int poolMaxSize         = 100;

        // ─────────────────────────────────────────────
        //  Juice Events — subscribe in JuiceManager
        // ─────────────────────────────────────────────
        public event Action<WeaponData, Vector2> OnWeaponFired;   // muzzle flash, screen shake
        public event Action<WeaponData, Vector2> OnBulletHit;    // hit stop, sprite flash, damage number
        public event Action<WeaponData>          OnWeaponAdded;  // WeaponVisual: spawn gun sprite
        public event Action<int, WeaponData>     OnWeaponReplaced; // slot index, new data

        public Vector2 AimDirection { get; private set; } = Vector2.right;

        // ─────────────────────────────────────────────
        //  Internal slot — pairs data with timer + pool
        // ─────────────────────────────────────────────
        private class WeaponSlot
        {
            public WeaponData          Data;
            public float               FireTimer;
            public IObjectPool<Bullet> Pool;
        }

        private readonly List<WeaponSlot> _slots = new();
        private AudioSource               _audio;
        private IInputProvider            _input;

        // Pre-allocated overlap buffer — no GC allocs per-frame
        private static readonly Collider2D[] _overlapBuffer = new Collider2D[32];

        // ─────────────────────────────────────────────
        //  Init
        // ─────────────────────────────────────────────
        private void Awake()
        {
            _audio             = gameObject.AddComponent<AudioSource>();
            _audio.playOnAwake = false;
            _audio.spatialBlend = 0f;

            // Find IInputProvider on same GameObject (MobileInputProvider or KeyboardInputProvider)
            foreach (var mb in GetComponents<MonoBehaviour>())
                if (mb is IInputProvider ip) { _input = ip; break; }

            foreach (var data in equippedWeapons)
                if (data != null) AddWeapon(data);
        }

        private WeaponSlot BuildSlot(WeaponData data)
        {
            var slot = new WeaponSlot { Data = data, FireTimer = 0f };

            slot.Pool = new ObjectPool<Bullet>(
                createFunc:      ()  => CreateBullet(data, slot.Pool),
                actionOnGet:     b   => b.gameObject.SetActive(true),
                actionOnRelease: b   => b.gameObject.SetActive(false),
                actionOnDestroy: b   => Destroy(b.gameObject),
                collectionCheck: false,
                defaultCapacity: poolDefaultCapacity,
                maxSize:         poolMaxSize
            );

            return slot;
        }

        private Bullet CreateBullet(WeaponData data, IObjectPool<Bullet> pool)
        {
            var go     = Instantiate(data.bulletPrefab);
            var bullet = go.GetComponent<Bullet>();

            // Wire juice events once at creation — no repeated subscription at runtime
            bullet.OnHitEnemy += (pos, wd) => OnBulletHit?.Invoke(wd, pos);

            return bullet;
        }

        // ─────────────────────────────────────────────
        //  Loop
        // ─────────────────────────────────────────────
        private void Update()
        {
            for (int i = 0; i < _slots.Count; i++)
                TickSlot(_slots[i]);
        }

        private void TickSlot(WeaponSlot slot)
        {
            slot.FireTimer -= Time.deltaTime;
            if (slot.FireTimer > 0f) return;
            if (_input == null || !_input.GetShootInput()) return;

            Fire(slot);
            slot.FireTimer = 1f / slot.Data.fireRate;
        }

        // ─────────────────────────────────────────────
        //  Fire
        // ─────────────────────────────────────────────
        private void Fire(WeaponSlot slot)
        {
            Vector2 origin = muzzlePoint != null
                             ? (Vector2)muzzlePoint.position
                             : (Vector2)transform.position;

            // One overlap query covers both cases
            int count = Physics2D.OverlapCircleNonAlloc(
                transform.position, slot.Data.detectionRange, _overlapBuffer, enemyLayer);

            if (count == 0) return;

            Vector2 baseDir = ChooseFireDirection(count, origin, slot.Data.detectionRange);

            AimDirection = baseDir;

            for (int i = 0; i < slot.Data.projectileCount; i++)
                SpawnBullet(slot, origin, ApplySpread(baseDir, slot.Data.spread));

            PlayFireAudio(slot.Data);
            OnWeaponFired?.Invoke(slot.Data, origin);
        }

        // Shoot toward movement direction if there is an enemy within a 70° cone that way;
        // otherwise aim at the nearest enemy.
        private Vector2 ChooseFireDirection(int count, Vector2 origin, float range)
        {
            Vector2 moveInput = _input != null ? _input.GetMoveInput() : Vector2.zero;

            if (moveInput.sqrMagnitude > 0.01f)
            {
                Vector2 moveDir = moveInput.normalized;
                const float cosThreshold = 0.34f; // cos(70°)

                for (int i = 0; i < count; i++)
                {
                    Vector2 toEnemy = ((Vector2)_overlapBuffer[i].transform.position
                                      - origin).normalized;
                    if (Vector2.Dot(moveDir, toEnemy) >= cosThreshold)
                        return moveDir; // enemy ahead — shoot in run direction
                }
            }

            // No enemy in movement direction (or standing still) — aim at nearest
            return NearestEnemyDir(count, origin);
        }

        private Vector2 NearestEnemyDir(int count, Vector2 origin)
        {
            float nearestSq = float.MaxValue;
            Vector2 dir     = Vector2.up;
            for (int i = 0; i < count; i++)
            {
                Vector2 toEnemy = (Vector2)_overlapBuffer[i].transform.position - origin;
                float sq = toEnemy.sqrMagnitude;
                if (sq < nearestSq) { nearestSq = sq; dir = toEnemy; }
            }
            return dir.normalized;
        }

        private void SpawnBullet(WeaponSlot slot, Vector2 origin, Vector2 direction)
        {
            Bullet bullet             = slot.Pool.Get();
            bullet.transform.position = origin;
            bullet.transform.right    = direction; // sprite faces travel direction
            bullet.Init(slot.Data, direction, slot.Pool);
        }

        private static Vector2 ApplySpread(Vector2 direction, float degrees)
        {
            if (degrees <= 0f) return direction;
            float angle = UnityEngine.Random.Range(-degrees, degrees);
            return Quaternion.Euler(0f, 0f, angle) * direction;
        }

        // ─────────────────────────────────────────────
        //  Audio
        // ─────────────────────────────────────────────
        private void PlayFireAudio(WeaponData data)
        {
            if (data.fireSound == null) return;
            _audio.pitch = UnityEngine.Random.Range(0.92f, 1.08f); // slight variation = never sounds robotic
            _audio.PlayOneShot(data.fireSound, data.volume);
        }

        // ─────────────────────────────────────────────
        //  Public API
        // ─────────────────────────────────────────────

        public int  WeaponCount             => _slots.Count;
        public bool HasWeapon(WeaponData d)   => _slots.Exists(s => s.Data == d);
        public void ForEachWeapon(Action<WeaponData> fn) { foreach (var s in _slots) fn(s.Data); }

        /// <summary>Equip a new weapon — called by the upgrade / loot system.</summary>
        public void AddWeapon(WeaponData data)
        {
            if (data == null) return;
            _slots.Add(BuildSlot(data));
            OnWeaponAdded?.Invoke(data);
        }

        /// <summary>Remove a weapon by data reference.</summary>
        public void RemoveWeapon(WeaponData data)
        {
            _slots.RemoveAll(s => s.Data == data);
        }

        /// <summary>Swap a weapon in a given slot index (upgrade path).</summary>
        public void ReplaceWeapon(int index, WeaponData newData)
        {
            if (index < 0 || index >= _slots.Count || newData == null) return;
            _slots[index] = BuildSlot(newData);
            OnWeaponReplaced?.Invoke(index, newData);
        }

        // ─────────────────────────────────────────────
        //  Editor Helpers
        // ─────────────────────────────────────────────
        private void OnDrawGizmosSelected()
        {
            if (equippedWeapons == null) return;
            Gizmos.color = new Color(1f, 0.25f, 0.25f, 0.2f);
            foreach (var data in equippedWeapons)
                if (data != null)
                    Gizmos.DrawWireSphere(transform.position, data.detectionRange);
        }
    }
}
