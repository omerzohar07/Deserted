using UnityEngine;

namespace Deserted.Core
{
    [CreateAssetMenu(menuName = "Deserted/Upgrades/Gems")]
    public class GemUpgrade : UpgradeDefinition
    {
        public int amount = 20;

        public override void Apply(GameObject player)
            => GameManager.Instance?.AddGems(amount);
    }
}
