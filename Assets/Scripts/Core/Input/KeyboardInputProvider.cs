// Deserted/Core/Input/KeyboardInputProvider.cs
// PC / Editor input. Replace with MobileJoystickInputProvider for device builds.

using UnityEngine;

namespace Deserted.Core
{
    public class KeyboardInputProvider : MonoBehaviour, IInputProvider
    {
        public Vector2 GetMoveInput()
        {
            return new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical")
            );
        }

        public bool GetDashInput()  => Input.GetKeyDown(KeyCode.Space);
        public bool GetShootInput() => Input.GetMouseButton(0);
    }
}
