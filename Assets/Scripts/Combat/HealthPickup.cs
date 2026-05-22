// Dropped by zombies on death. Fully heals the player on contact.
using UnityEngine;
using Deserted.Core;

namespace Deserted.Combat
{
    public class HealthPickup : MonoBehaviour
    {
        [SerializeField] private float lifetime = 8f;

        private void Start() => Destroy(gameObject, lifetime);

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (!other.CompareTag("Player")) return;
            if (other.TryGetComponent<Health>(out var health))
            {
                health.Heal(health.Max); // full heal
                Destroy(gameObject);
            }
        }
    }
}
