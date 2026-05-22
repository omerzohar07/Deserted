using UnityEngine;
using UnityEngine.UI;
using System.Collections;
using Deserted.Core;

namespace Deserted.UI
{
    public class GameOverUI : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Text       waveSurvivedText;
        [SerializeField] private Text       finalScoreText;

        private void Start()
        {
            panel.SetActive(false);

            if (GameManager.Instance != null)
                GameManager.Instance.OnGameOver += Show;
        }

        private void OnDestroy()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnGameOver -= Show;
        }

        private bool _waitingForRestart;

        private void Update()
        {
            if (!_waitingForRestart) return;

            // Any key, mouse click, or touch restarts
            if (Input.anyKeyDown || (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began))
                GameManager.Instance?.RestartGame();
        }

        private void Show()
        {
            panel.SetActive(true);

            if (waveSurvivedText != null && GameManager.Instance != null)
                waveSurvivedText.text = $"Reached Wave {GameManager.Instance.Wave}";

            if (finalScoreText != null && GameManager.Instance != null)
                finalScoreText.text = $"Score: {GameManager.Instance.Score}";

            // Real-time delay — Invoke uses scaled time and won't fire when timeScale = 0
            StartCoroutine(EnableRestartAfterDelay());
        }

        private IEnumerator EnableRestartAfterDelay()
        {
            yield return new WaitForSecondsRealtime(0.8f);
            _waitingForRestart = true;
        }

        public void OnRestartPressed()
        {
            GameManager.Instance?.RestartGame();
        }
    }
}
