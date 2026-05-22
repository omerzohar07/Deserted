using UnityEngine;
using UnityEngine.UI;
using Deserted.Core;

namespace Deserted.UI
{
    public class HUDWatcher : MonoBehaviour
    {
        [SerializeField] private Text waveText;
        [SerializeField] private Text scoreText;
        [SerializeField] private Text gemText;
        [SerializeField] private Text levelText;

        private void Start()
        {
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnWaveChanged  += w => { if (waveText)  waveText.text  = $"Wave {w}"; };
                GameManager.Instance.OnScoreChanged += s => { if (scoreText) scoreText.text = $"Score: {s}"; };
                GameManager.Instance.OnGemsChanged  += g => { if (gemText)   gemText.text   = $"Gems: {g}"; };

                if (waveText)  waveText.text  = $"Wave {GameManager.Instance.Wave}";
                if (scoreText) scoreText.text = $"Score: {GameManager.Instance.Score}";
                if (gemText)   gemText.text   = $"Gems: {GameManager.Instance.Gems}";
            }

            if (XpSystem.Instance != null)
            {
                XpSystem.Instance.OnLevelUp   += lvl => { if (levelText) levelText.text = $"LVL {lvl}"; };
                XpSystem.Instance.OnXpChanged += (cur, max) =>
                {
                    if (levelText) levelText.text = $"LVL {XpSystem.Instance.Level}  {cur}/{max}";
                };
            }
            if (levelText) levelText.text = "LVL 1";
        }
    }
}
