using UnityEngine;

namespace Deserted.Core
{
    [CreateAssetMenu(menuName = "Deserted/Upgrades/Max Health")]
    public class MaxHealthUpgrade : UpgradeDefinition
    {
        public float healthBonus = 30f;

        public override void Apply(GameObject player)
        {
            if (player.TryGetComponent<Health>(out var h))
                h.AddMaxHealth(healthBonus);
        }
    }
}
