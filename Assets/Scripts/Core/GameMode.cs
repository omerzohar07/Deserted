// Stores the control mode chosen on the main menu. Persists across scene loads.
namespace Deserted.Core
{
    public static class GameMode
    {
        public static bool IsMobile { get; set; } = false;
    }
}
