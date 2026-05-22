// World-space health bar that floats above the player and stays horizontal
// even during the death spin animation.
using UnityEngine;
using Deserted.Core;

namespace Deserted.UI
{
    public class WorldHealthBar : MonoBehaviour
    {
        [SerializeField] private Health trackedHealth;
        [SerializeField] private float  yOffset   = 0.85f;
        [SerializeField] private float  barWidth  = 0.75f;
        [SerializeField] private float  barHeight = 0.10f;

        private Transform      _bgTransform;
        private Transform      _fillTransform;
        private SpriteRenderer _fillRenderer;

        private static readonly Color ColorFull  = new Color(0.20f, 0.90f, 0.20f);
        private static readonly Color ColorHalf  = new Color(1.00f, 0.75f, 0.00f);
        private static readonly Color ColorEmpty = new Color(0.90f, 0.10f, 0.10f);

        private static Sprite _pixel;

        private void Awake()
        {
            if (trackedHealth == null)
                trackedHealth = GetComponent<Health>();

            BuildBar();
        }

        private void BuildBar()
        {
            var spr = GetPixelSprite();

            var bgGo = new GameObject("HPBar_BG");
            bgGo.transform.SetParent(transform, false);
            var bgSr = bgGo.AddComponent<SpriteRenderer>();
            bgSr.sprite       = spr;
            bgSr.color        = new Color(0.08f, 0.08f, 0.08f, 0.85f);
            bgSr.sortingOrder = 10;
            _bgTransform = bgGo.transform;

            var fillGo = new GameObject("HPBar_Fill");
            fillGo.transform.SetParent(transform, false);
            _fillRenderer              = fillGo.AddComponent<SpriteRenderer>();
            _fillRenderer.sprite       = spr;
            _fillRenderer.color        = ColorFull;
            _fillRenderer.sortingOrder = 11;
            _fillTransform = fillGo.transform;
        }

        private void LateUpdate()
        {
            if (trackedHealth == null) return;

            float t = trackedHealth.Max > 0f
                ? trackedHealth.Current / trackedHealth.Max
                : 0f;

            // Position above player in world space regardless of player rotation
            Vector3 barCenter = transform.position + Vector3.up * yOffset;

            // Background — slightly wider than fill
            _bgTransform.position  = barCenter;
            _bgTransform.rotation  = Quaternion.identity;
            _bgTransform.localScale = new Vector3(barWidth + 0.06f, barHeight + 0.04f, 1f);

            // Fill — grows from left
            float fillW = barWidth * Mathf.Clamp01(t);
            _fillTransform.rotation  = Quaternion.identity;
            _fillTransform.localScale = new Vector3(fillW, barHeight, 1f);
            _fillTransform.position  = new Vector3(
                barCenter.x - barWidth * 0.5f + fillW * 0.5f,
                barCenter.y,
                barCenter.z - 0.01f);

            _fillRenderer.color = t > 0.5f
                ? Color.Lerp(ColorHalf,  ColorFull,  (t - 0.5f) * 2f)
                : Color.Lerp(ColorEmpty, ColorHalf,  t * 2f);
        }

        private static Sprite GetPixelSprite()
        {
            if (_pixel != null) return _pixel;
            var tex = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            tex.SetPixel(0, 0, Color.white);
            tex.Apply();
            _pixel = Sprite.Create(tex, new Rect(0, 0, 1, 1), new Vector2(0.5f, 0.5f), 1f);
            return _pixel;
        }
    }
}
