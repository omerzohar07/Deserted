using UnityEngine;
using UnityEngine.SceneManagement;
using System;
using Deserted.Core;

namespace Deserted.Core
{
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        public enum GameState { Playing, GameOver }
        public GameState State { get; private set; } = GameState.Playing;

        public int Wave  { get; private set; } = 0;
        public int Score { get; private set; } = 0;
        public int Gems  { get; private set; } = 0;

        public event Action<int> OnWaveChanged;
        public event Action<int> OnScoreChanged;
        public event Action<int> OnGemsChanged;
        public event Action      OnGameOver;

        private void Awake()
        {
            if (Instance != null) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 60;
            Screen.sleepTimeout        = SleepTimeout.NeverSleep;
            Screen.orientation         = ScreenOrientation.Portrait;
            Time.timeScale             = 1f;
            Gems = 30;
        }

        public void AddScore(int amount)
        {
            Score += amount;
            OnScoreChanged?.Invoke(Score);
        }

        public void SetWave(int wave)
        {
            Wave = wave;
            OnWaveChanged?.Invoke(Wave);
        }

        public void AddGems(int amount)
        {
            Gems += amount;
            OnGemsChanged?.Invoke(Gems);
        }

        public bool SpendGems(int amount)
        {
            if (Gems < amount) return false;
            Gems -= amount;
            OnGemsChanged?.Invoke(Gems);
            return true;
        }

        public void TriggerGameOver()
        {
            if (State == GameState.GameOver) return;
            State = GameState.GameOver;
            Time.timeScale = 0f;
            OnGameOver?.Invoke();
        }

        public void RestartGame()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("TestScene");
        }
    }
}
