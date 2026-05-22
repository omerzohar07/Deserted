using UnityEngine;
using System;

namespace Deserted.Core
{
    public class XpSystem : MonoBehaviour
    {
        public static XpSystem Instance { get; private set; }

        [SerializeField] private int baseXp = 40;

        public int Level     { get; private set; } = 1;
        public int CurrentXp { get; private set; } = 0;
        public int XpToNext  => Mathf.RoundToInt(baseXp * Mathf.Pow(Level, 1.25f));

        public event Action<int>      OnLevelUp;   // new level number
        public event Action<int, int> OnXpChanged; // currentXp, xpToNext

        private void Awake()
        {
            if (Instance != null) { Destroy(this); return; }
            Instance = this;
        }

        public void AddXp(int amount)
        {
            if (GameManager.Instance?.State == GameManager.GameState.GameOver) return;

            CurrentXp += amount;
            while (CurrentXp >= XpToNext)
            {
                CurrentXp -= XpToNext;
                Level++;
                OnLevelUp?.Invoke(Level);
            }
            OnXpChanged?.Invoke(CurrentXp, XpToNext);
        }
    }
}
