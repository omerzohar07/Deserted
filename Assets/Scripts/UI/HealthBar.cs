// Deserted/UI/HealthBar.cs
// Attach to the health bar container in the HUD canvas.
// Call SetSource() at runtime or wire trackedHealth in the Inspector.

using UnityEngine;
using UnityEngine.UI;
using System;
using Deserted.Core;

namespace Deserted.UI
{
    public class HealthBar : MonoBehaviour
    {
        [SerializeField] private Health trackedHealth;
        [SerializeField] private Image  fillImage;

        [SerializeField] private Color fullColor  = new Color(0.20f, 0.90f, 0.20f); // green
        [SerializeField] private Color halfColor  = new Color(1.00f, 0.75f, 0.00f); // yellow
        [SerializeField] private Color emptyColor = new Color(0.90f, 0.10f, 0.10f); // red

        /// <summary>Hot-swap the Health source at runtime (respawn, new player, etc.).</summary>
        public void SetSource(Health health)
        {
            trackedHealth = health;
        }

        private void Start()
        {
            // Self-heal: if the serialized reference wasn't saved, find by name at runtime.
            if (fillImage == null)
                fillImage = transform.Find("Fill")?.GetComponent<Image>();
            if (fillImage != null)
            {
                fillImage.type       = Image.Type.Filled;
                fillImage.fillMethod = Image.FillMethod.Horizontal;
                fillImage.fillOrigin = 0; // fill from left
            }
        }

        private void Update()
        {
            // Fallback: find player Health if reference is missing
            if (trackedHealth == null)
            {
                var player = GameObject.FindGameObjectWithTag("Player");
                if (player != null) trackedHealth = player.GetComponent<Health>();
            }
            Refresh();
        }

        private void Refresh()
        {
            if (trackedHealth == null || fillImage == null) return;

            float t = trackedHealth.Max > 0f
                ? trackedHealth.Current / trackedHealth.Max
                : 0f;

            fillImage.fillAmount = t;

            // Green → Yellow → Red gradient based on HP
            fillImage.color = t > 0.5f
                ? Color.Lerp(halfColor,  fullColor,  (t - 0.5f) * 2f)
                : Color.Lerp(emptyColor, halfColor,  t * 2f);
        }
    }
}
