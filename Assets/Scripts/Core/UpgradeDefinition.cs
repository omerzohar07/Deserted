// Base class for every level-up reward. Subclass and override Apply() to add new types.
// Examples: gems, weapons, companions, speed boost, dash upgrades...
using UnityEngine;

namespace Deserted.Core
{
    public abstract class UpgradeDefinition : ScriptableObject
    {
        public string upgradeName = "Upgrade";
        [TextArea(1, 3)] public string description = "";
        public Sprite icon; // optional — shown on the card

        /// <summary>Called once when the player picks this upgrade.</summary>
        public abstract void Apply(GameObject player);
    }
}
