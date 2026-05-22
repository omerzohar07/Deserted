// Handles player death: spins + shrinks the character, then triggers game over.
using UnityEngine;
using System.Collections;
using Deserted.Combat;

namespace Deserted.Core
{
    [RequireComponent(typeof(Health))]
    public class PlayerDeath : MonoBehaviour
    {
        private Health _health;

        private void Awake()
        {
            _health = GetComponent<Health>();
            _health.OnDied += OnPlayerDied;
        }

        private void OnDestroy()
        {
            if (_health != null) _health.OnDied -= OnPlayerDied;
        }

        private void OnPlayerDied()
        {
            // Freeze controls immediately so the player can't move or shoot during animation
            var motor = GetComponent<PlayerMotor>();
            if (motor != null) motor.enabled = false;
            var ws = GetComponent<WeaponSystem>();
            if (ws != null) ws.enabled = false;

            StartCoroutine(DeathAnimation());
        }

        private IEnumerator DeathAnimation()
        {
            float elapsed   = 0f;
            const float dur = 0.7f;
            Vector3 origScale = transform.localScale;
            float angle       = 0f;

            while (elapsed < dur)
            {
                // unscaledDeltaTime so the animation still plays if timeScale changes
                elapsed += Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(elapsed / dur);

                // Spin accelerates from 200°/s to 900°/s while shrinking to zero
                angle += Mathf.Lerp(200f, 900f, t) * Time.unscaledDeltaTime;
                transform.rotation   = Quaternion.Euler(0f, 0f, angle);
                transform.localScale = Vector3.Lerp(origScale, Vector3.zero, t * t);

                yield return null;
            }

            transform.localScale = Vector3.zero;
            GameManager.Instance?.TriggerGameOver();
        }
    }
}
