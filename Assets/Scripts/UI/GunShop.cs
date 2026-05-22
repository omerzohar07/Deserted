using UnityEngine;
using UnityEngine.UI;
using System;
using Deserted.Core;
using Deserted.Combat;
using System.Collections.Generic;

namespace Deserted.UI
{
    public class GunShop : MonoBehaviour
    {
        [Serializable]
        public struct ShopEntry
        {
            public WeaponData weapon;
            public int        cost;
        }

        [Serializable]
        public struct DashUpgradeEntry
        {
            public string label;
            public float  damageBonus;
            public int    cost;
        }

        [Header("UI Refs")]
        [SerializeField] private GameObject  panel;
        [SerializeField] private Text        gemCountText;
        [SerializeField] private Transform   cardContainer;
        [SerializeField] private Text        feedbackText;

        [Header("Weapons")]
        [SerializeField] private ShopEntry[] catalogue;

        [Header("Dash Upgrades")]
        [SerializeField] private DashUpgradeEntry[] dashUpgrades;

        private const int MaxWeaponSlots = 3;

        private WeaponSystem WeaponSys =>
            _ws != null ? _ws : (_ws = FindObjectOfType<WeaponSystem>());
        private WeaponSystem _ws;

        private DashAttack DashAttackComp =>
            _da != null ? _da : (_da = FindObjectOfType<DashAttack>());
        private DashAttack _da;

        private bool     _isOpen;
        private Button[] _buyButtons;
        private Text[]   _costLabels;
        private Text[]   _buyLabels;

        private HashSet<int> _purchasedDashUpgrades = new HashSet<int>();
        private Button[]     _dashBuyButtons;
        private Text[]       _dashBuyLabels;

        // ── Lifecycle ────────────────────────────────────────────────────────
        private void Start()
        {
            if (GameManager.Instance != null)
                GameManager.Instance.OnGemsChanged += _ => RefreshAll();

            BuildCards();
            panel.SetActive(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Tab)) Toggle();
        }

        // ── Public API ───────────────────────────────────────────────────────
        public void Toggle() { if (_isOpen) Close(); else Open(); }

        public void Open()
        {
            _isOpen = true;
            panel.SetActive(true);
            if (feedbackText) feedbackText.text = "";
            RefreshAll();
        }

        public void Close()
        {
            _isOpen = false;
            panel.SetActive(false);
        }

        // ── Card Building ────────────────────────────────────────────────────
        private void BuildCards()
        {
            if (cardContainer == null) return;
            if (catalogue == null || catalogue.Length == 0) { BuildDashCards(); return; }

            _buyButtons = new Button[catalogue.Length];
            _costLabels = new Text[catalogue.Length];
            _buyLabels  = new Text[catalogue.Length];

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            for (int i = 0; i < catalogue.Length; i++)
            {
                int idx = i;

                var card = new GameObject($"Card_{i}");
                card.transform.SetParent(cardContainer, false);
                var cardRect = card.AddComponent<RectTransform>();
                cardRect.sizeDelta = new Vector2(0f, 110f);
                card.AddComponent<Image>().color = new Color(0.15f, 0.15f, 0.15f, 0.95f);

                var layout = card.AddComponent<HorizontalLayoutGroup>();
                layout.padding              = new RectOffset(14, 14, 8, 8);
                layout.spacing              = 14f;
                layout.childAlignment       = TextAnchor.MiddleLeft;
                layout.childControlHeight   = true;
                layout.childControlWidth    = false;
                layout.childForceExpandHeight = true;
                layout.childForceExpandWidth  = false;

                // Info column
                var infoGo = new GameObject("Info");
                infoGo.transform.SetParent(card.transform, false);
                infoGo.AddComponent<RectTransform>().sizeDelta = new Vector2(330f, 0f);
                infoGo.AddComponent<VerticalLayoutGroup>().childControlHeight = false;

                var nameText = MakeText(infoGo, "Name", font, 34,
                    TextAnchor.MiddleLeft, Color.white, new Vector2(330f, 40f));
                nameText.text = catalogue[i].weapon != null ? catalogue[i].weapon.weaponName : "???";

                var statText = MakeText(infoGo, "Stats", font, 24,
                    TextAnchor.MiddleLeft, new Color(0.75f, 0.75f, 0.75f), new Vector2(330f, 30f));
                statText.text = BuildStatLine(catalogue[i].weapon);

                // Cost
                var costGo = new GameObject("Cost");
                costGo.transform.SetParent(card.transform, false);
                costGo.AddComponent<RectTransform>().sizeDelta = new Vector2(130f, 0f);
                var costTxt = MakeText(costGo, "CostTxt", font, 30,
                    TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.1f), new Vector2(130f, 40f));
                costTxt.text = $"{catalogue[i].cost} gems";
                _costLabels[i] = costTxt;

                // Buy button — ALWAYS interactable; feedback on fail
                var btnGo = new GameObject("BuyBtn");
                btnGo.transform.SetParent(card.transform, false);
                btnGo.AddComponent<RectTransform>().sizeDelta = new Vector2(150f, 0f);
                var btnImg = btnGo.AddComponent<Image>();
                btnImg.color = new Color(0.1f, 0.55f, 0.15f);
                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = btnImg;
                // Disable color tinting so we control the color ourselves
                var colors = btn.colors;
                colors.disabledColor = colors.normalColor;
                btn.colors = colors;

                var btnLbl = MakeText(btnGo, "Label", font, 30,
                    TextAnchor.MiddleCenter, Color.white, new Vector2(150f, 40f));
                btnLbl.text = "BUY";

                btn.onClick.AddListener(() => Buy(idx));

                _buyButtons[i] = btn;
                _buyLabels[i]  = btnLbl;
            }

            BuildDashCards();
        }

        private void BuildDashCards()
        {
            if (dashUpgrades == null || dashUpgrades.Length == 0) return;

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Divider header
            var divGo = new GameObject("DashHeader");
            divGo.transform.SetParent(cardContainer, false);
            var divRect = divGo.AddComponent<RectTransform>();
            divRect.sizeDelta = new Vector2(0f, 50f);
            divGo.AddComponent<Image>().color = new Color(0.08f, 0.08f, 0.20f, 0.95f);
            var divTxt = MakeText(divGo, "Lbl", font, 30, TextAnchor.MiddleCenter,
                new Color(0.5f, 0.7f, 1f), new Vector2(0f, 50f));
            divTxt.text = "⚡  DASH UPGRADES";

            _dashBuyButtons = new Button[dashUpgrades.Length];
            _dashBuyLabels  = new Text[dashUpgrades.Length];

            for (int i = 0; i < dashUpgrades.Length; i++)
            {
                int idx  = i;
                var entry = dashUpgrades[i];

                var card = new GameObject($"DashCard_{i}");
                card.transform.SetParent(cardContainer, false);
                var cardRect = card.AddComponent<RectTransform>();
                cardRect.sizeDelta = new Vector2(0f, 110f);
                card.AddComponent<Image>().color = new Color(0.10f, 0.10f, 0.20f, 0.95f);

                var layout = card.AddComponent<HorizontalLayoutGroup>();
                layout.padding              = new RectOffset(14, 14, 8, 8);
                layout.spacing              = 14f;
                layout.childAlignment       = TextAnchor.MiddleLeft;
                layout.childControlHeight   = true;
                layout.childControlWidth    = false;
                layout.childForceExpandHeight = true;
                layout.childForceExpandWidth  = false;

                var infoGo = new GameObject("Info");
                infoGo.transform.SetParent(card.transform, false);
                infoGo.AddComponent<RectTransform>().sizeDelta = new Vector2(330f, 0f);
                infoGo.AddComponent<VerticalLayoutGroup>().childControlHeight = false;

                var nameText = MakeText(infoGo, "Name", font, 34,
                    TextAnchor.MiddleLeft, new Color(0.6f, 0.8f, 1f), new Vector2(330f, 40f));
                nameText.text = entry.label;

                var statText = MakeText(infoGo, "Stats", font, 24,
                    TextAnchor.MiddleLeft, new Color(0.75f, 0.75f, 0.75f), new Vector2(330f, 30f));
                statText.text = $"+{entry.damageBonus} dash damage";

                var costGo = new GameObject("Cost");
                costGo.transform.SetParent(card.transform, false);
                costGo.AddComponent<RectTransform>().sizeDelta = new Vector2(130f, 0f);
                var costTxt = MakeText(costGo, "CostTxt", font, 30,
                    TextAnchor.MiddleCenter, new Color(1f, 0.85f, 0.1f), new Vector2(130f, 40f));
                costTxt.text = $"{entry.cost} gems";

                var btnGo = new GameObject("BuyBtn");
                btnGo.transform.SetParent(card.transform, false);
                btnGo.AddComponent<RectTransform>().sizeDelta = new Vector2(150f, 0f);
                var btnImg = btnGo.AddComponent<Image>();
                btnImg.color = new Color(0.10f, 0.40f, 0.70f);
                var btn = btnGo.AddComponent<Button>();
                btn.targetGraphic = btnImg;

                var btnLbl = MakeText(btnGo, "Label", font, 30,
                    TextAnchor.MiddleCenter, Color.white, new Vector2(150f, 40f));
                btnLbl.text = "BUY";

                btn.onClick.AddListener(() => BuyDashUpgrade(idx));

                _dashBuyButtons[i] = btn;
                _dashBuyLabels[i]  = btnLbl;
            }
        }

        // ── Buy Logic ────────────────────────────────────────────────────────
        private void Buy(int index)
        {
            if (catalogue == null || index >= catalogue.Length) return;
            var entry = catalogue[index];

            if (entry.weapon == null)         { ShowFeedback("Weapon data missing!"); return; }
            if (WeaponSys == null)            { ShowFeedback("WeaponSystem not found!"); return; }
            if (WeaponSys.HasWeapon(entry.weapon)) { ShowFeedback("Already equipped!"); return; }
            if (GameManager.Instance == null) { ShowFeedback("GameManager missing!"); return; }

            int gems = GameManager.Instance.Gems;
            if (gems < entry.cost)
            {
                ShowFeedback($"Need {entry.cost - gems} more gems!");
                return;
            }

            GameManager.Instance.SpendGems(entry.cost);

            // Replace the current weapon (slot 0) if one exists, otherwise just add.
            if (WeaponSys.WeaponCount > 0)
                WeaponSys.ReplaceWeapon(0, entry.weapon);
            else
                WeaponSys.AddWeapon(entry.weapon);

            ShowFeedback($"{entry.weapon.weaponName} equipped!");
            RefreshAll();
        }

        private void BuyDashUpgrade(int index)
        {
            if (dashUpgrades == null || index >= dashUpgrades.Length) return;
            if (_purchasedDashUpgrades.Contains(index)) { ShowFeedback("Already purchased!"); return; }
            if (GameManager.Instance == null)            { ShowFeedback("GameManager missing!"); return; }

            var entry = dashUpgrades[index];
            int gems  = GameManager.Instance.Gems;
            if (gems < entry.cost) { ShowFeedback($"Need {entry.cost - gems} more gems!"); return; }

            GameManager.Instance.SpendGems(entry.cost);
            _purchasedDashUpgrades.Add(index);

            if (DashAttackComp != null)
                DashAttackComp.dashDamage += entry.damageBonus;

            ShowFeedback($"{entry.label} upgraded! Dash DMG: {DashAttackComp?.dashDamage}");
            RefreshAll();
        }

        private void ShowFeedback(string msg)
        {
            if (feedbackText == null) return;
            feedbackText.text = msg;
            CancelInvoke(nameof(ClearFeedback));
            Invoke(nameof(ClearFeedback), 2f);
        }
        private void ClearFeedback() { if (feedbackText) feedbackText.text = ""; }

        // ── Refresh ──────────────────────────────────────────────────────────
        private void RefreshAll()
        {
            int gems = GameManager.Instance?.Gems ?? 0;
            if (gemCountText) gemCountText.text = $"Gems: {gems}";

            // Weapons
            if (_buyButtons != null && catalogue != null)
            {
                for (int i = 0; i < _buyButtons.Length; i++)
                {
                    if (_buyButtons[i] == null) continue;
                    var entry      = catalogue[i];
                    bool owned     = WeaponSys != null && WeaponSys.HasWeapon(entry.weapon);
                    bool canAfford = gems >= entry.cost;

                    if (_buyLabels[i] != null)
                        _buyLabels[i].text = owned ? "EQUIPPED" : "BUY";

                    var img = _buyButtons[i].GetComponent<Image>();
                    if (img)
                        img.color = owned      ? new Color(0.25f, 0.25f, 0.25f)
                                  : canAfford  ? new Color(0.1f,  0.55f, 0.15f)
                                  :              new Color(0.5f,  0.35f, 0.05f);
                }
            }

            // Dash upgrades
            if (_dashBuyButtons != null && dashUpgrades != null)
            {
                for (int i = 0; i < _dashBuyButtons.Length; i++)
                {
                    if (_dashBuyButtons[i] == null) continue;
                    bool bought    = _purchasedDashUpgrades.Contains(i);
                    bool canAfford = gems >= dashUpgrades[i].cost;

                    if (_dashBuyLabels[i] != null)
                        _dashBuyLabels[i].text = bought ? "DONE" : "BUY";

                    var img = _dashBuyButtons[i].GetComponent<Image>();
                    if (img)
                        img.color = bought     ? new Color(0.25f, 0.25f, 0.25f)
                                  : canAfford  ? new Color(0.10f, 0.40f, 0.70f)
                                  :              new Color(0.30f, 0.20f, 0.40f);
                }
            }
        }

        // ── Helpers ──────────────────────────────────────────────────────────
        private static string BuildStatLine(WeaponData w)
        {
            if (w == null) return "";
            string line = $"DMG {w.damage}  |  {w.fireRate}/s";
            if (w.projectileCount > 1) line += $"  |  x{w.projectileCount}";
            if (w.pierceCount     > 0) line += $"  |  pierce {w.pierceCount}";
            return line;
        }

        private static Text MakeText(GameObject parent, string name, Font font,
            int size, TextAnchor anchor, Color color, Vector2 sizeDelta)
        {
            var go  = new GameObject(name);
            go.transform.SetParent(parent.transform, false);
            go.AddComponent<RectTransform>().sizeDelta = sizeDelta;
            var txt = go.AddComponent<Text>();
            txt.font = font; txt.fontSize = size;
            txt.alignment = anchor; txt.color = color; txt.text = "";
            return txt;
        }
    }
}
