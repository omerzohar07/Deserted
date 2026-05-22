// Deserted/Core/Input/IInputProvider.cs
// Abstract input contract — swap KeyboardInputProvider for MobileJoystickInputProvider
// without touching PlayerMotor.

using UnityEngine;

namespace Deserted.Core
{
    public interface IInputProvider
    {
        Vector2 GetMoveInput();
        bool    GetDashInput();
        bool    GetShootInput();
    }
}
