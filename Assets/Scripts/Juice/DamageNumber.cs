using UnityEngine;
using UnityEngine.Pool;

namespace Deserted.Juice
{
    [RequireComponent(typeof(TextMesh))]
    public class DamageNumber : MonoBehaviour
    {
        private TextMesh                  _text;
        private IObjectPool<DamageNumber> _pool;
        private float                     _timer;

        private const float Duration  = 0.9f;
        private const float FloatSpeed = 2.2f;

        private void Awake() => _text = GetComponent<TextMesh>();

        public void Init(float damage, Vector3 worldPos, IObjectPool<DamageNumber> pool)
        {
            _pool  = pool;
            _timer = Duration;

            transform.position = worldPos + new Vector3(
                Random.Range(-0.35f, 0.35f), 0.4f, 0f);

            _text.text     = Mathf.CeilToInt(damage).ToString();
            _text.color    = new Color(1f, 0.92f, 0.1f, 1f);
            _text.fontSize = damage >= 20 ? 22 : 18;  // crits pop bigger
        }

        private void Update()
        {
            _timer -= Time.unscaledDeltaTime;
            float t = _timer / Duration;

            transform.Translate(Vector3.up * FloatSpeed * Time.unscaledDeltaTime, Space.World);

            var c = _text.color;
            c.a        = Mathf.Clamp01(t * 1.5f);
            _text.color = c;

            if (_timer <= 0f)
                _pool?.Release(this);
        }
    }
}
