using UnityEngine;
using Deserted.Combat;

namespace Deserted.Core
{
    [CreateAssetMenu(menuName = "Deserted/Upgrades/Dash Damage")]
    public class DashDamageUpgrade : UpgradeDefinition
    {
        public float damageBonus = 20f;

        public override void Apply(GameObject player)
        {
            if (player.TryGetComponent<DashAttack>(out var da))
                da.dashDamage += damageBonus;
        }
    }
}
