// Unified input: touch joystick on mobile / phone-mode, WASD + mouse on PC mode.
// mobileOnlyObjects (FIRE btn, DASH btn) are hidden automatically in PC mode.
using UnityEngine;
using Deserted.Core;

namespace Deserted.UI
{
    public class MobileInputProvider : MonoBehaviour, IInputProvider
    {
        [Header("Joystick UI")]
        [SerializeField] private RectTransform joystickOuter;
        [SerializeField] private RectTransform joystickKnob;
        [SerializeField] private float         joystickRadius = 110f;

        [Header("Hide in PC mode")]
        [SerializeField] private GameObject[] mobileOnlyObjects; // FIRE btn, DASH btn

        private Vector2 _moveInput;
        private bool    _dashQueued;
        private bool    _firePressing;

        // Touch
        private int     _joystickFingerId = -1;
        private Vector2 _joystickOrigin;

        // Mouse joystick (phone-on-PC)
        private bool    _mouseJoystickActive;
        private Vector2 _mouseJoystickOrigin;

        private bool UseMobile => Application.isMobilePlatform || GameMode.IsMobile;

        // ── IInputProvider ────────────────────────────────────────────────
        public Vector2 GetMoveInput() => _moveInput;

        public bool GetDashInput()
        {
            if (_dashQueued) { _dashQueued = false; return true; }
            return Input.GetKeyDown(KeyCode.Space);
        }

        public bool GetShootInput()
        {
            if (_firePressing) return true;
            // PC mode: right half of screen mouse button also fires
            if (!UseMobile)
                return Input.GetMouseButton(0) && Input.mousePosition.x >= Screen.width * 0.5f;
            return false;
        }

        public void OnDashButtonPressed() => _dashQueued = true;
        public void OnFireButtonDown()    => _firePressing = true;
        public void OnFireButtonUp()      => _firePressing = false;

        // ── Lifecycle ─────────────────────────────────────────────────────
        private void Start()
        {
            // Show on-screen buttons only in phone / mobile mode
            bool mobile = UseMobile;
            foreach (var go in mobileOnlyObjects)
                if (go != null) go.SetActive(mobile);
        }

        private void Update()
        {
            if (Application.isMobilePlatform)
            {
                HandleTouches();
                return;
            }

            if (GameMode.IsMobile)
                HandleMouseJoystick();
            else
                HandleKeyboard();
        }

        // ── PC mode: WASD ─────────────────────────────────────────────────
        private void HandleKeyboard()
        {
            _moveInput = new Vector2(
                Input.GetAxisRaw("Horizontal"),
                Input.GetAxisRaw("Vertical")).normalized;
        }

        // ── Phone-on-PC: mouse joystick ───────────────────────────────────
        private void HandleMouseJoystick()
        {
            bool leftHalf = Input.mousePosition.x < Screen.width * 0.5f;

            if (Input.GetMouseButtonDown(0) && leftHalf)
            {
                _mouseJoystickActive = true;
                _mouseJoystickOrigin = Input.mousePosition;
                ShowJoystick(Input.mousePosition);
            }

            if (_mouseJoystickActive)
            {
                if (Input.GetMouseButton(0))
                {
                    Vector2 delta   = (Vector2)Input.mousePosition - _mouseJoystickOrigin;
                    Vector2 clamped = Vector2.ClampMagnitude(delta, joystickRadius);
                    _moveInput = clamped / joystickRadius;
                    if (joystickKnob != null)
                        joystickKnob.anchoredPosition = clamped;
                }
                else
                {
                    _mouseJoystickActive = false;
                    _moveInput           = Vector2.zero;
                    HideJoystick();
                }
            }
        }

        // ── Touch joystick ────────────────────────────────────────────────
        private void HandleTouches()
        {
            bool joystickFound = false;

            for (int i = 0; i < Input.touchCount; i++)
            {
                Touch t = Input.GetTouch(i);
                if (t.position.x > Screen.width * 0.5f) continue;

                joystickFound = true;

                if (t.phase == TouchPhase.Began)
                {
                    _joystickFingerId = t.fingerId;
                    _joystickOrigin   = t.position;
                    ShowJoystick(t.position);
                }

                if (t.fingerId != _joystickFingerId) continue;

                if (t.phase == TouchPhase.Moved || t.phase == TouchPhase.Stationary)
                {
                    Vector2 delta   = t.position - _joystickOrigin;
                    Vector2 clamped = Vector2.ClampMagnitude(delta, joystickRadius);
                    _moveInput = clamped / joystickRadius;
                    if (joystickKnob != null)
                        joystickKnob.anchoredPosition = clamped;
                }

                if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled)
                {
                    _joystickFingerId = -1;
                    _moveInput        = Vector2.zero;
                    HideJoystick();
                }
            }

            if (!joystickFound && _joystickFingerId == -1)
                _moveInput = Vector2.zero;
        }

        private void ShowJoystick(Vector2 screenPos)
        {
            if (joystickOuter == null) return;
            joystickOuter.gameObject.SetActive(true);
            joystickOuter.position = screenPos;
            if (joystickKnob != null) joystickKnob.anchoredPosition = Vector2.zero;
        }

        private void HideJoystick()
        {
            if (joystickOuter != null)
                joystickOuter.gameObject.SetActive(false);
        }
    }
}
