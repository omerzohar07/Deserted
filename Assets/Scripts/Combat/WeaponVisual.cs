// Attach to Player. Spawns a floating gun sprite for each equipped weapon.
// Slots: right side, left side, top. All guns rotate to match AimDirection.
using UnityEngine;
using System.Collections.Generic;

namespace Deserted.Combat
{
    [RequireComponent(typeof(WeaponSystem))]
    public class WeaponVisual : MonoBehaviour
    {
        private static readonly Vector3[] SlotOffsets =
        {
            new Vector3( 0.32f,  0.00f, 0f),
            new Vector3(-0.32f,  0.00f, 0f),
            new Vector3( 0.00f,  0.32f, 0f),
        };

        private WeaponSystem _ws;
        private readonly List<SpriteRenderer> _visuals = new();

        private void Start()
        {
            _ws = GetComponent<WeaponSystem>();
            _ws.OnWeaponAdded    += AddVisual;
            _ws.OnWeaponReplaced += ReplaceVisual;
            _ws.ForEachWeapon(AddVisual); // catch weapons already equipped at startup
        }

        private void OnDestroy()
        {
            if (_ws == null) return;
            _ws.OnWeaponAdded    -= AddVisual;
            _ws.OnWeaponReplaced -= ReplaceVisual;
        }

        private void Update()
        {
            if (_ws == null || _visuals.Count == 0) return;

            Vector2 dir   = _ws.AimDirection;
            float   angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            bool    left  = dir.x < 0f;

            foreach (var sr in _visuals)
            {
                if (sr == null) continue;
                // When pointing left, flip vertically and add 180° so the barrel
                // still faces the aim direction without appearing upside-down.
                sr.flipY = left;
                sr.transform.localRotation = Quaternion.Euler(0f, 0f, left ? angle + 180f : angle);
            }
        }

        private void AddVisual(WeaponData data)
        {
            int slot = _visuals.Count;
            if (slot >= SlotOffsets.Length || data == null || data.weaponSprite == null) return;

            var go = new GameObject($"GunVis_{data.weaponName}");
            go.transform.SetParent(transform);
            go.transform.localPosition = SlotOffsets[slot];
            go.transform.localScale    = new Vector3(0.65f, 0.65f, 1f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite       = data.weaponSprite;
            sr.sortingOrder = 2;

            _visuals.Add(sr);
        }

        // Swaps the sprite for an existing slot — no GameObject churn needed.
        private void ReplaceVisual(int slot, WeaponData data)
        {
            if (slot < 0 || slot >= _visuals.Count) return;
            if (_visuals[slot] != null && data?.weaponSprite != null)
                _visuals[slot].sprite = data.weaponSprite;
        }
    }
}
