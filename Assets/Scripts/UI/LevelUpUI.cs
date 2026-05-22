// Shows 3 random upgrade cards on level-up. Pauses the game while choosing.
// Lives on an always-active controller object — panel itself starts inactive.
using UnityEngine;
using UnityEngine.UI;
using Deserted.Core;

namespace Deserted.UI
{
    public class LevelUpUI : MonoBehaviour
    {
        [SerializeField] private GameObject          panel;
        [SerializeField] private Text                levelText;
        [SerializeField] private Transform           cardContainer;
        [SerializeField] public  UpgradeDefinition[] upgradePool;

        private GameObject _player;
        private Font       _font;

        private void Start()
        {
            _player = GameObject.FindGameObjectWithTag("Player");
            _font   = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            if (XpSystem.Instance != null)
                XpSystem.Instance.OnLevelUp += Show;

            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (XpSystem.Instance != null)
                XpSystem.Instance.OnLevelUp -= Show;
        }

        private void Show(int level)
        {
            if (upgradePool == null || upgradePool.Length == 0) return;

            if (levelText) levelText.text = $"LEVEL  {level}!";

            foreach (Transform child in cardContainer)
                Destroy(child.gameObject);

            foreach (var upgrade in PickRandom(upgradePool, 3))
                BuildCard(upgrade);

            panel.SetActive(true);
            Time.timeScale = 0f;
        }

        private void BuildCard(UpgradeDefinition upgrade)
        {
            var card = new GameObject("Card");
            card.transform.SetParent(cardContainer, false);
            var cardRect = card.AddComponent<RectTransform>();
            cardRect.sizeDelta = new Vector2(280f, 0f);
            card.AddComponent<Image>().color = new Color(0.11f, 0.11f, 0.18f, 0.97f);

            var vlg = card.AddComponent<VerticalLayoutGroup>();
            vlg.padding              = new RectOffset(14, 14, 16, 16);
            vlg.spacing              = 12f;
            vlg.childControlWidth    = true;
            vlg.childControlHeight   = false;
            vlg.childForceExpandWidth = true;

            // Icon (optional)
            if (upgrade.icon != null)
            {
                var iconGo = new GameObject("Icon");
                iconGo.transform.SetParent(card.transform, false);
                iconGo.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 80f);
                var iconImg = iconGo.AddComponent<Image>();
                iconImg.sprite         = upgrade.icon;
                iconImg.preserveAspect = true;
            }

            AddLabel(card.transform, "Name", upgrade.upgradeName, 34, Color.white,          new Vector2(0f, 44f));
            AddLabel(card.transform, "Desc", upgrade.description,  26, new Color(0.75f,0.75f,0.75f), new Vector2(0f, 52f));

            // PICK button
            var btnGo = new GameObject("PickBtn");
            btnGo.transform.SetParent(card.transform, false);
            btnGo.AddComponent<RectTransform>().sizeDelta = new Vector2(0f, 58f);
            btnGo.AddComponent<Image>().color = new Color(0.14f, 0.52f, 0.85f);
            var btn = btnGo.AddComponent<Button>();
            AddLabel(btnGo.transform, "Label", "PICK", 30, Color.white, new Vector2(0f, 58f));

            var captured = upgrade;
            btn.onClick.AddListener(() => Pick(captured));
        }

        private void AddLabel(Transform parent, string name, string content,
            int size, Color color, Vector2 sizeDelta)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>().sizeDelta = sizeDelta;
            var txt = go.AddComponent<Text>();
            txt.text      = content;
            txt.font      = _font;
            txt.fontSize  = size;
            txt.color     = color;
            txt.alignment = TextAnchor.MiddleCenter;
        }

        private void Pick(UpgradeDefinition upgrade)
        {
            if (_player != null) upgrade.Apply(_player);
            panel.SetActive(false);
            Time.timeScale = 1f;
        }

        private static UpgradeDefinition[] PickRandom(UpgradeDefinition[] pool, int count)
        {
            var copy = (UpgradeDefinition[])pool.Clone();
            for (int i = copy.Length - 1; i > 0; i--)
            {
                int j = Random.Range(0, i + 1);
                (copy[i], copy[j]) = (copy[j], copy[i]);
            }
            int n      = Mathf.Min(count, copy.Length);
            var result = new UpgradeDefinition[n];
            for (int i = 0; i < n; i++) result[i] = copy[i];
            return result;
        }
    }
}
