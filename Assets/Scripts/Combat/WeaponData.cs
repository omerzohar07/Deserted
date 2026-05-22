// Deserted/Combat/WeaponData.cs
// ScriptableObject — all weapon tuning lives here, zero code changes needed.
// Right-click in Project → Create → Deserted → Weapon Data

using UnityEngine;

namespace Deserted.Combat
{
    [CreateAssetMenu(fileName = "New WeaponData", menuName = "Deserted/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        [Header("Identity")]
        public string weaponName = "Six-Shooter";

        [Header("Combat")]
        public float fireRate        = 2f;    // shots per second
        public float damage          = 10f;
        public float bulletSpeed     = 14f;
        public float detectionRange  = 8f;    // auto-aim radius
        [Range(0f, 45f)]
        public float spread          = 3f;    // max angle deviation in degrees
        public int   projectileCount = 1;     // >1 = shotgun burst
        public int   pierceCount     = 0;     // enemies a single bullet passes through

        [Header("Visual")]
        public Sprite weaponSprite;       // shown on the player when equipped

        [Header("Prefabs")]
        public GameObject bulletPrefab;
        public GameObject muzzleFlashPrefab;  // optional — pooled VFX

        [Header("Audio")]
        public AudioClip fireSound;
        [Range(0f, 1f)]
        public float volume = 0.8f;

        [Header("Juice")]
        public float screenShakeIntensity = 0.08f;
        public float hitStopDuration      = 0.04f;
        public bool  hapticOnFire         = false; // save haptics for shotguns / big guns
        public bool  hapticOnHit          = true;
    }
}
